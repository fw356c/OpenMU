// <copyright file="CastleHuntFeeService.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.CastleSiege.HuntFee;

using MUnique.OpenMU.GameLogic.CashShop;
using MUnique.OpenMU.GameLogic.CoinBalances;
using MUnique.OpenMU.GameLogic.Views.Inventory;
using MUnique.OpenMU.Persistence;

/// <summary>
/// Validates and charges the entry fee of the Land of Trials, which the guild master of the castle owner sets as any
/// combination of zen, coins and items.
/// </summary>
/// <remarks>
/// The fee is charged all or nothing: everything is checked before anything is taken. The zen goes to the tribute
/// (<see cref="CastleSiegeData.TributeMoney"/>) as before, the coins to the coin vault (<see cref="CastleSiegeData.ChestWCoinC"/>
/// etc.) and the items to the castle chest (<see cref="CastleSiegeData.Chest"/>).
/// </remarks>
public static class CastleHuntFeeService
{
    /// <summary>
    /// The coin types which are kept in the account, like the cash shop does.
    /// </summary>
    internal static readonly CastleHuntFeeCoinType[] AccountCoinTypes = [CastleHuntFeeCoinType.WCoinC, CastleHuntFeeCoinType.WCoinP, CastleHuntFeeCoinType.GoblinPoints];

    /// <summary>
    /// Increments the version of the entry fee, after it changed.
    /// </summary>
    /// <param name="siegeData">The castle siege data.</param>
    public static void IncrementFeeVersion(CastleSiegeData siegeData)
    {
        siegeData.HuntFeeVersion = siegeData.HuntFeeVersion is >= int.MaxValue or < 0 ? 1 : siegeData.HuntFeeVersion + 1;
    }

    /// <summary>
    /// Gets the fee as it's charged: only coins and items which are still allowed by the configuration, within its limits.
    /// </summary>
    /// <param name="context">The castle siege context.</param>
    /// <param name="configuration">The configuration.</param>
    /// <returns>The fee.</returns>
    public static CastleHuntFee GetFee(CastleSiegeContext context, CastleHuntFeeConfiguration configuration)
    {
        var data = context.SiegeData;

        // The zen fee may also be set in the window of the senior, up to its own limit.
        var maximumZen = Math.Max(configuration.GetMaximum(CastleHuntFeeCoinType.Zen), CastleSiegeTaxProvider.MaximumHuntTax);
        var items = new List<CastleHuntFeeItem>(context.HuntFeeItems.Count);
        foreach (var item in context.HuntFeeItems)
        {
            if (configuration.GetAllowedItem(item.ItemGroup, item.ItemNumber, item.ItemLevel) is { MaximumQuantity: > 0 } allowed
                && item.Quantity > 0)
            {
                items.Add(item with { Quantity = Math.Min(item.Quantity, allowed.MaximumQuantity) });
            }
        }

        return new CastleHuntFee(
            Math.Clamp(data.TaxHunt, 0, maximumZen),
            Math.Clamp(data.HuntFeeWCoinC, 0, configuration.GetMaximum(CastleHuntFeeCoinType.WCoinC)),
            Math.Clamp(data.HuntFeeWCoinP, 0, configuration.GetMaximum(CastleHuntFeeCoinType.WCoinP)),
            Math.Clamp(data.HuntFeeGoblinPoints, 0, configuration.GetMaximum(CastleHuntFeeCoinType.GoblinPoints)),
            items);
    }

    /// <summary>
    /// Validates a fee which the guild master of the castle owner wants to set.
    /// </summary>
    /// <param name="fee">The fee.</param>
    /// <param name="configuration">The configuration.</param>
    /// <returns>The result of the validation; <see cref="CastleHuntFeeSetResult.Success"/>, if it's valid.</returns>
    public static CastleHuntFeeSetResult Validate(CastleHuntFee fee, CastleHuntFeeConfiguration configuration)
    {
        foreach (var coinType in Enum.GetValues<CastleHuntFeeCoinType>())
        {
            var amount = fee.GetCoins(coinType);
            if (amount < 0 || amount > configuration.GetMaximum(coinType))
            {
                return CastleHuntFeeSetResult.Invalid;
            }
        }

        if (fee.Items.Count > CastleHuntFeeConfiguration.MaximumFeeItemEntries)
        {
            return CastleHuntFeeSetResult.Invalid;
        }

        var kinds = new HashSet<(byte, short, byte)>();
        foreach (var item in fee.Items)
        {
            if (configuration.GetAllowedItem(item.ItemGroup, item.ItemNumber, item.ItemLevel) is not { } allowed)
            {
                return CastleHuntFeeSetResult.ItemNotAllowed;
            }

            if (item.Quantity == 0
                || item.Quantity > allowed.MaximumQuantity
                || !kinds.Add((item.ItemGroup, item.ItemNumber, item.ItemLevel)))
            {
                return CastleHuntFeeSetResult.Invalid;
            }
        }

        return CastleHuntFeeSetResult.Success;
    }

    /// <summary>
    /// Charges the entry fee of the Land of Trials, if the player has to pay it. It's checked completely before anything is taken.
    /// </summary>
    /// <param name="player">The entering player.</param>
    /// <param name="context">The castle siege context.</param>
    /// <param name="configuration">The configuration.</param>
    /// <param name="expectedFeeVersion">The version of the fee which the client showed; <see langword="null"/>, if the client doesn't know it.</param>
    /// <returns>The result.</returns>
    public static async ValueTask<CastleHuntZoneEnterResult> TryChargeAsync(Player player, CastleSiegeContext context, CastleHuntFeeConfiguration configuration, int? expectedFeeVersion)
    {
        var allianceGuildId = await CastleSiegeTaxProvider.GetPersistentAllianceMasterGuildIdAsync(player).ConfigureAwait(false);
        await context.ExecutionLock.WaitAsync().ConfigureAwait(false);
        try
        {
            var data = context.SiegeData;
            if (!context.Configuration.Enabled || !data.IsOccupied || data.OwnerGuildId is null)
            {
                return CastleHuntZoneEnterResult.Other;
            }

            if (expectedFeeVersion is { } version && version != data.HuntFeeVersion)
            {
                return CastleHuntZoneEnterResult.FeeChanged;
            }

            if (allianceGuildId == data.OwnerGuildId)
            {
                return CastleHuntZoneEnterResult.Success;
            }

            if (!data.IsHuntZoneEnabled)
            {
                return CastleHuntZoneEnterResult.Closed;
            }

            var fee = GetFee(context, configuration);
            if (fee.IsFree)
            {
                return CastleHuntZoneEnterResult.Success;
            }

            return await ChargeAsync(player, context, configuration, fee).ConfigureAwait(false);
        }
        finally
        {
            context.ExecutionLock.Release();
        }
    }

    /// <summary>
    /// Gets the number of items of a stack, which is its durability for stackable items.
    /// </summary>
    /// <param name="item">The item.</param>
    /// <returns>The number of items.</returns>
    internal static int GetCount(Item item) => item.IsStackable() ? Math.Max((int)item.Durability, 0) : 1;

    /// <summary>
    /// Gets the free slots of the castle chest, in ascending order.
    /// </summary>
    /// <param name="persistentData">The persistent castle siege data.</param>
    /// <param name="configuration">The configuration.</param>
    /// <returns>The free slots.</returns>
    internal static Queue<byte> GetFreeChestSlots(CastleSiegeData persistentData, CastleHuntFeeConfiguration configuration)
    {
        var usedSlots = persistentData.Chest?.Items.Select(i => (int)i.ItemSlot).ToHashSet() ?? [];
        var capacity = configuration.GetChestCapacity();
        var freeSlots = new Queue<byte>();
        if (usedSlots.Count >= capacity)
        {
            return freeSlots;
        }

        for (var slot = 0; slot < capacity; slot++)
        {
            if (!usedSlots.Contains(slot))
            {
                freeSlots.Enqueue((byte)slot);
            }
        }

        return freeSlots;
    }

    /// <summary>
    /// Converts the coin type to the one of the cash shop.
    /// </summary>
    /// <param name="coinType">The coin type, other than zen.</param>
    /// <returns>The coin type of the cash shop.</returns>
    internal static CashShopCoinType ToCashShopCoinType(CastleHuntFeeCoinType coinType) => coinType switch
    {
        CastleHuntFeeCoinType.WCoinC => CashShopCoinType.WCoinC,
        CastleHuntFeeCoinType.WCoinP => CashShopCoinType.WCoinP,
        CastleHuntFeeCoinType.GoblinPoints => CashShopCoinType.GoblinPoints,
        _ => throw new ArgumentOutOfRangeException(nameof(coinType), coinType, null),
    };

    private static async ValueTask<CastleHuntZoneEnterResult> ChargeAsync(Player player, CastleSiegeContext context, CastleHuntFeeConfiguration configuration, CastleHuntFee fee)
    {
        if (player.Money < fee.Zen)
        {
            return CastleHuntZoneEnterResult.NotEnoughZen;
        }

        var hasCoinFee = AccountCoinTypes.Any(coinType => fee.GetCoins(coinType) > 0);
        if (hasCoinFee)
        {
            await player.ApplyPendingCashShopCoinGrantsAsync().ConfigureAwait(false);
            if (player.Account is not { } account
                || AccountCoinTypes.Any(coinType => fee.GetCoins(coinType) > account.GetCashShopCoins(ToCashShopCoinType(coinType))))
            {
                return CastleHuntZoneEnterResult.NotEnoughCoins;
            }
        }

        if (PlanItems(player, fee) is not { } plannedItems)
        {
            return CastleHuntZoneEnterResult.MissingItems;
        }

        if (!hasCoinFee && plannedItems.Count == 0)
        {
            // Zen only, like the fee without this feature: it's saved with the economy state.
            if (fee.Zen > 0 && !CollectZen(player, context, fee.Zen))
            {
                return CastleHuntZoneEnterResult.NotEnoughZen;
            }

            player.Logger.LogInformation("Castle hunt zone fee: {player} paid {fee}.", player, fee);
            return CastleHuntZoneEnterResult.Success;
        }

        return await context.RunWithPersistentDataAsync(
            async (persistenceContext, persistentData) =>
            {
                var freeSlots = GetFreeChestSlots(persistentData, configuration);
                if (freeSlots.Count < plannedItems.Count)
                {
                    player.Logger.LogWarning("Castle hunt zone fee: the castle chest is full, {player} can't pay the items of {fee}.", player, fee);
                    await player.ShowLocalizedBlueMessageAsync(nameof(PlayerMessage.CastleChestFull)).ConfigureAwait(false);
                    return CastleHuntZoneEnterResult.Other;
                }

                await TakeFeeAsync(player, context, persistenceContext, persistentData, fee, plannedItems, freeSlots).ConfigureAwait(false);
                return CastleHuntZoneEnterResult.Success;
            }).ConfigureAwait(false);
    }

    private static async ValueTask TakeFeeAsync(
        Player player,
        CastleSiegeContext context,
        IContext persistenceContext,
        CastleSiegeData persistentData,
        CastleHuntFee fee,
        List<(Item Item, int Count)> plannedItems,
        Queue<byte> freeSlots)
    {
        var chest = persistentData.Chest ??= persistenceContext.CreateNew<ItemStorage>();
        var chestItems = new List<Item>(plannedItems.Count);
        foreach (var (item, count) in plannedItems)
        {
            var chestItem = persistenceContext.CreateNew<Item>();
            chestItem.AssignValues(item);
            chestItem.ItemSlot = freeSlots.Dequeue();
            if (item.IsStackable())
            {
                chestItem.Durability = count;
            }

            chestItems.Add(chestItem);
        }

        // Everything was checked before, so the player has all of it.
        if (fee.Zen > 0)
        {
            CollectZen(player, context, fee.Zen);
        }

        var account = player.Account;
        foreach (var coinType in AccountCoinTypes)
        {
            var amount = fee.GetCoins(coinType);
            if (amount > 0 && account is not null)
            {
                var cashShopCoinType = ToCashShopCoinType(coinType);
                account.SetCashShopCoins(cashShopCoinType, account.GetCashShopCoins(cashShopCoinType) - amount);
                AddToCoinVault(context.SiegeData, coinType, amount);
            }
        }

        foreach (var (item, count) in plannedItems)
        {
            if (item.IsStackable() && count < item.Durability)
            {
                item.Durability -= count;
                await player.InvokeViewPlugInAsync<IItemDurabilityChangedPlugIn>(p => p.ItemDurabilityChangedAsync(item, false)).ConfigureAwait(false);
            }
            else
            {
                await player.DestroyInventoryItemAsync(item).ConfigureAwait(false);
            }
        }

        if (AccountCoinTypes.Any(coinType => fee.GetCoins(coinType) > 0))
        {
            await player.ShowCoinBalancesAsync().ConfigureAwait(false);
        }

        // The player is saved first: if the server stopped in between, the castle would rather lose the fee than
        // the player keep it twice.
        await TrySavePlayerAsync(player).ConfigureAwait(false);

        foreach (var chestItem in chestItems)
        {
            chest.Items.Add(chestItem);
        }

        context.CopyScalarStateTo(persistentData);
        await context.CopyHuntFeeItemsAsync(persistenceContext, persistentData).ConfigureAwait(false);
        try
        {
            await persistenceContext.SaveChangesAsync().ConfigureAwait(false);
            context.IsEconomyPersistencePending = false;
        }
        catch (Exception ex)
        {
            context.IsEconomyPersistencePending = true;
            player.Logger.LogError(ex, "Castle hunt zone fee: the castle chest couldn't be saved after {player} paid {fee}; its items are lost: {items}", player, fee, string.Join(", ", chestItems));
        }

        player.Logger.LogInformation(
            "Castle hunt zone fee: {player} paid {fee}; the castle chest got {items}.",
            player,
            fee,
            string.Join(", ", chestItems.Select(i => $"{i} in slot {i.ItemSlot}")));
    }

    private static bool CollectZen(Player player, CastleSiegeContext context, int zen)
    {
        if (context.SiegeData.TributeMoney > long.MaxValue - zen || !player.TryRemoveMoney(zen))
        {
            return false;
        }

        context.SiegeData.TributeMoney += zen;
        context.IsEconomyPersistencePending = true;
        return true;
    }

    private static void AddToCoinVault(CastleSiegeData data, CastleHuntFeeCoinType coinType, int amount)
    {
        switch (coinType)
        {
            case CastleHuntFeeCoinType.WCoinC:
                data.ChestWCoinC = SaturatingAdd(data.ChestWCoinC, amount);
                break;
            case CastleHuntFeeCoinType.WCoinP:
                data.ChestWCoinP = SaturatingAdd(data.ChestWCoinP, amount);
                break;
            case CastleHuntFeeCoinType.GoblinPoints:
                data.ChestGoblinPoints = SaturatingAdd(data.ChestGoblinPoints, amount);
                break;
        }
    }

    private static long SaturatingAdd(long value, int amount) => value > long.MaxValue - amount ? long.MaxValue : value + amount;

    private static async ValueTask TrySavePlayerAsync(Player player)
    {
        try
        {
            if (!await player.SaveProgressAsync().ConfigureAwait(false))
            {
                player.Logger.LogWarning("Castle hunt zone fee: the progress of {player} couldn't be saved after paying; it's saved with the next save.", player);
            }
        }
        catch (Exception ex)
        {
            player.Logger.LogError(ex, "Castle hunt zone fee: the progress of {player} couldn't be saved after paying; it's saved with the next save.", player);
        }
    }

    /// <summary>
    /// Plans which items of the inventory pay the items of the fee.
    /// </summary>
    /// <returns>The items with the number which is taken of each; <see langword="null"/>, if the player doesn't have all of them.</returns>
    private static List<(Item Item, int Count)>? PlanItems(Player player, CastleHuntFee fee)
    {
        var result = new List<(Item Item, int Count)>();
        if (fee.Items.Count == 0)
        {
            return result;
        }

        if (player.Inventory is not { } inventory)
        {
            return null;
        }

        var candidates = inventory.Items
            .Where(item => item.ItemSlot >= InventoryConstants.EquippableSlotsCount && item.Definition is not null)
            .OrderBy(item => item.ItemSlot)
            .ToList();
        foreach (var feeItem in fee.Items)
        {
            var remaining = (int)feeItem.Quantity;
            foreach (var item in candidates.Where(feeItem.Matches))
            {
                if (remaining <= 0)
                {
                    break;
                }

                var count = Math.Min(GetCount(item), remaining);
                if (count <= 0)
                {
                    continue;
                }

                result.Add((item, count));
                remaining -= count;
            }

            if (remaining > 0)
            {
                return null;
            }
        }

        return result;
    }
}
