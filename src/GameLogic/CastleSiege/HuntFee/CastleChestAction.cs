// <copyright file="CastleChestAction.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.CastleSiege.HuntFee;

using MUnique.OpenMU.GameLogic.CashShop;
using MUnique.OpenMU.GameLogic.CoinBalances;
using MUnique.OpenMU.GameLogic.Views.CastleSiege;
using MUnique.OpenMU.GameLogic.Views.Inventory;

/// <summary>
/// Opens the castle chest at the senior NPC and takes items and coins out of it. Only the guild master of the castle
/// owner takes; the items go into his inventory, the coins to the account.
/// </summary>
/// <remarks>
/// The chest and its coin vault belong to the castle: when the castle gets a new owner, its guild master gets them.
/// </remarks>
public sealed class CastleChestAction
{
    private readonly CastleSiegeTaxProvider _taxProvider = new();

    /// <summary>
    /// Shows the content of the castle chest.
    /// </summary>
    /// <param name="player">The player.</param>
    /// <param name="context">The castle siege context.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    public async ValueTask OpenAsync(Player player, CastleSiegeContext? context)
    {
        if (context is not { Configuration.Enabled: true } || !IsAtSenior(player))
        {
            return;
        }

        var isOwnerGuildMaster = await this._taxProvider.IsOwnerGuildMasterAsync(player, context).ConfigureAwait(false);
        await context.ExecutionLock.WaitAsync().ConfigureAwait(false);
        try
        {
            await this.ShowContentAsync(player, context, isOwnerGuildMaster).ConfigureAwait(false);
        }
        finally
        {
            context.ExecutionLock.Release();
        }
    }

    /// <summary>
    /// Takes an item out of the castle chest into the inventory.
    /// </summary>
    /// <param name="player">The player.</param>
    /// <param name="context">The castle siege context.</param>
    /// <param name="slot">The slot of the item in the chest.</param>
    /// <returns>The result.</returns>
    public async ValueTask<CastleChestResult> TakeItemAsync(Player player, CastleSiegeContext? context, int slot)
    {
        return await this.RunAsOwnerGuildMasterAsync(player, context, () => TakeItemCoreAsync(player, context!, slot)).ConfigureAwait(false);
    }

    /// <summary>
    /// Takes coins out of the coin vault of the castle into the account.
    /// </summary>
    /// <param name="player">The player.</param>
    /// <param name="context">The castle siege context.</param>
    /// <param name="coinType">The coin type.</param>
    /// <param name="amount">The amount.</param>
    /// <returns>The result.</returns>
    public async ValueTask<CastleChestResult> TakeCoinsAsync(Player player, CastleSiegeContext? context, CastleHuntFeeCoinType coinType, long amount)
    {
        return await this.RunAsOwnerGuildMasterAsync(player, context, () => TakeCoinsCoreAsync(player, context!, coinType, amount)).ConfigureAwait(false);
    }

    private static bool IsAtSenior(Player player) => player.OpenedNpc?.Definition.NpcWindow == NpcWindow.CastleSeniorNPC;

    private static async ValueTask<CastleChestResult> TakeItemCoreAsync(Player player, CastleSiegeContext context, int slot)
    {
        if (slot is < 0 or > byte.MaxValue || player.Inventory is not { } inventory)
        {
            return CastleChestResult.Invalid;
        }

        return await context.RunWithPersistentDataAsync(
            async (persistenceContext, persistentData) =>
            {
                if (persistentData.Chest?.Items.FirstOrDefault(i => i.ItemSlot == slot) is not { } chestItem)
                {
                    return CastleChestResult.Invalid;
                }

                var item = player.PersistenceContext.CreateNew<Item>();
                item.AssignValues(chestItem);
                if (!await inventory.AddItemAsync(item).ConfigureAwait(false))
                {
                    await player.PersistenceContext.DeleteAsync(item).ConfigureAwait(false);
                    await player.ShowLocalizedBlueMessageAsync(nameof(PlayerMessage.InventoryFull)).ConfigureAwait(false);
                    return CastleChestResult.InventoryFull;
                }

                persistentData.Chest.Items.Remove(chestItem);
                await persistenceContext.DeleteAsync(chestItem).ConfigureAwait(false);
                try
                {
                    await persistenceContext.SaveChangesAsync().ConfigureAwait(false);
                }
                catch (Exception ex)
                {
                    // The item stays in the chest, so it's taken out of the inventory again.
                    player.Logger.LogError(ex, "Castle chest: the chest couldn't be saved when {player} took {item}.", player, chestItem);
                    await inventory.RemoveItemAsync(item).ConfigureAwait(false);
                    await player.PersistenceContext.DeleteAsync(item).ConfigureAwait(false);
                    return CastleChestResult.Failed;
                }

                await player.InvokeViewPlugInAsync<IItemAppearPlugIn>(p => p.ItemAppearAsync(item)).ConfigureAwait(false);
                await TrySavePlayerAsync(player).ConfigureAwait(false);
                player.Logger.LogInformation("Castle chest: {player} took {item} from slot {slot}.", player, item, slot);
                return CastleChestResult.Success;
            }).ConfigureAwait(false);
    }

    private static async ValueTask<CastleChestResult> TakeCoinsCoreAsync(Player player, CastleSiegeContext context, CastleHuntFeeCoinType coinType, long amount)
    {
        if (coinType is not (CastleHuntFeeCoinType.WCoinC or CastleHuntFeeCoinType.WCoinP or CastleHuntFeeCoinType.GoblinPoints)
            || amount <= 0
            || player.Account is not { } account)
        {
            return CastleChestResult.Invalid;
        }

        var data = context.SiegeData;
        var cashShopCoinType = CastleHuntFeeService.ToCashShopCoinType(coinType);
        var balance = account.GetCashShopCoins(cashShopCoinType);
        var vault = GetVault(data, coinType);
        if (amount > vault || balance + amount > int.MaxValue)
        {
            return CastleChestResult.Invalid;
        }

        SetVault(data, coinType, vault - amount);
        try
        {
            await context.SaveOwnerAsync().ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            player.Logger.LogError(ex, "Castle chest: the coin vault couldn't be saved when {player} took {amount} {coinType}.", player, amount, coinType);
            SetVault(data, coinType, vault);
            return CastleChestResult.Failed;
        }

        account.SetCashShopCoins(cashShopCoinType, (int)(balance + amount));
        await player.ShowCoinBalancesAsync().ConfigureAwait(false);
        await TrySavePlayerAsync(player).ConfigureAwait(false);
        player.Logger.LogInformation("Castle chest: {player} took {amount} {coinType} from the coin vault, {vault} left.", player, amount, coinType, vault - amount);
        return CastleChestResult.Success;
    }

    private static long GetVault(CastleSiegeData data, CastleHuntFeeCoinType coinType) => coinType switch
    {
        CastleHuntFeeCoinType.WCoinC => data.ChestWCoinC,
        CastleHuntFeeCoinType.WCoinP => data.ChestWCoinP,
        CastleHuntFeeCoinType.GoblinPoints => data.ChestGoblinPoints,
        _ => 0,
    };

    private static void SetVault(CastleSiegeData data, CastleHuntFeeCoinType coinType, long value)
    {
        switch (coinType)
        {
            case CastleHuntFeeCoinType.WCoinC:
                data.ChestWCoinC = value;
                break;
            case CastleHuntFeeCoinType.WCoinP:
                data.ChestWCoinP = value;
                break;
            case CastleHuntFeeCoinType.GoblinPoints:
                data.ChestGoblinPoints = value;
                break;
        }
    }

    private static async ValueTask TrySavePlayerAsync(Player player)
    {
        try
        {
            if (!await player.SaveProgressAsync().ConfigureAwait(false))
            {
                player.Logger.LogWarning("Castle chest: the progress of {player} couldn't be saved; it's saved with the next save.", player);
            }
        }
        catch (Exception ex)
        {
            player.Logger.LogError(ex, "Castle chest: the progress of {player} couldn't be saved; it's saved with the next save.", player);
        }
    }

    private async ValueTask<CastleChestResult> RunAsOwnerGuildMasterAsync(Player player, CastleSiegeContext? context, Func<ValueTask<CastleChestResult>> operation)
    {
        var result = CastleChestResult.Failed;
        if (context is { Configuration.Enabled: true } && IsAtSenior(player))
        {
            var ownerGuildId = await CastleSiegeTaxProvider.GetPersistentGuildMasterIdAsync(player).ConfigureAwait(false);
            await context.ExecutionLock.WaitAsync().ConfigureAwait(false);
            try
            {
                if (!context.SiegeData.IsOccupied || ownerGuildId is null || ownerGuildId != context.SiegeData.OwnerGuildId)
                {
                    result = CastleChestResult.NotOwnerGuildMaster;
                }
                else
                {
                    result = await operation().ConfigureAwait(false);
                }

                await player.InvokeViewPlugInAsync<ICastleHuntFeeViewPlugIn>(view => view.ShowCastleChestResultAsync(result)).ConfigureAwait(false);
                if (result == CastleChestResult.Success)
                {
                    await this.ShowContentAsync(player, context, true).ConfigureAwait(false);
                }
            }
            finally
            {
                context.ExecutionLock.Release();
            }
        }
        else
        {
            await player.InvokeViewPlugInAsync<ICastleHuntFeeViewPlugIn>(view => view.ShowCastleChestResultAsync(result)).ConfigureAwait(false);
        }

        return result;
    }

    /// <summary>
    /// Shows the content of the chest. Players other than the guild master of the castle owner don't see it.
    /// It has to be called while holding the <see cref="CastleSiegeContext.ExecutionLock"/>.
    /// </summary>
    private async ValueTask ShowContentAsync(Player player, CastleSiegeContext context, bool isOwnerGuildMaster)
    {
        if (!isOwnerGuildMaster)
        {
            await player.InvokeViewPlugInAsync<ICastleHuntFeeViewPlugIn>(view => view.ShowCastleChestAsync(false, 0, 0, 0, [])).ConfigureAwait(false);
            return;
        }

        var data = context.SiegeData;
        await context.RunWithPersistentDataAsync(
            async (_, persistentData) =>
            {
                var items = persistentData.Chest?.Items.OrderBy(i => i.ItemSlot).ToList() ?? [];
                await player.InvokeViewPlugInAsync<ICastleHuntFeeViewPlugIn>(
                        view => view.ShowCastleChestAsync(true, data.ChestWCoinC, data.ChestWCoinP, data.ChestGoblinPoints, items))
                    .ConfigureAwait(false);
                return true;
            }).ConfigureAwait(false);
    }
}
