// <copyright file="JewelBankAction.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.JewelBank;

using MUnique.OpenMU.DataModel.Configuration.Items;
using MUnique.OpenMU.GameLogic.Views;
using MUnique.OpenMU.GameLogic.Views.Inventory;

/// <summary>
/// The actions of the jewel bank: showing the balances, depositing jewels of the inventory and withdrawing jewels into it.
/// The balances belong to the account, so all characters of an account share them.
/// </summary>
public class JewelBankAction
{
    /// <summary>
    /// The number of jewels with which the client asks to withdraw as many jewels as possible.
    /// </summary>
    public const int MaximumCount = ushort.MaxValue;

    /// <summary>
    /// Shows the balances of the jewel bank.
    /// </summary>
    /// <param name="player">The player.</param>
    public async ValueTask OpenAsync(Player player)
    {
        if (await GetConfigurationAsync(player).ConfigureAwait(false) is { } configuration)
        {
            await ShowBalancesAsync(player, configuration).ConfigureAwait(false);
        }
    }

    /// <summary>
    /// Deposits jewels and their packs of the inventory into the jewel bank.
    /// </summary>
    /// <param name="player">The player.</param>
    /// <param name="jewelId">The id of the jewel.</param>
    /// <param name="maximumCount">The maximum number of jewels; 0 for all of the inventory.</param>
    /// <returns>The number of deposited jewels.</returns>
    public async ValueTask<int> DepositAsync(Player player, byte jewelId, int maximumCount)
    {
        if (await GetJewelAsync(player, jewelId).ConfigureAwait(false) is not var (configuration, jewel)
            || player.Inventory is not { } inventory)
        {
            return 0;
        }

        var remaining = maximumCount <= 0 ? int.MaxValue : maximumCount;
        var deposited = 0;
        var items = inventory.Items
            .Where(i => i.ItemSlot >= InventoryConstants.EquippableSlotsCount && i.ItemSlot < InventoryConstants.FirstStoreItemSlotIndex)
            .Select(i => (Item: i, Count: GetJewelCount(jewel, i)))
            .Where(i => i.Count > 0)
            .OrderByDescending(i => i.Count)
            .ToList();
        foreach (var (item, count) in items)
        {
            if (count > remaining)
            {
                continue;
            }

            await player.DestroyInventoryItemAsync(item).ConfigureAwait(false);
            remaining -= count;
            deposited += count;
        }

        if (deposited == 0)
        {
            await player.ShowLocalizedBlueMessageAsync(nameof(PlayerMessage.JewelBankNothingToDeposit)).ConfigureAwait(false);
        }
        else
        {
            var balance = GetOrCreateBalance(player, jewel);
            balance.Count += deposited;
        }

        await ShowBalancesAsync(player, configuration).ConfigureAwait(false);
        return deposited;
    }

    /// <summary>
    /// Withdraws jewels of the jewel bank into the inventory, as far as there is space.
    /// </summary>
    /// <param name="player">The player.</param>
    /// <param name="jewelId">The id of the jewel.</param>
    /// <param name="count">The number of jewels.</param>
    /// <param name="asPacks">If set to <c>true</c>, the jewels are withdrawn as packs of the highest possible level, and the rest as single jewels.</param>
    /// <returns>The number of withdrawn jewels.</returns>
    public async ValueTask<int> WithdrawAsync(Player player, byte jewelId, int count, bool asPacks)
    {
        if (await GetJewelAsync(player, jewelId).ConfigureAwait(false) is not var (configuration, jewel)
            || player.Inventory is not { } inventory
            || count <= 0)
        {
            return 0;
        }

        var balance = GetOrCreateBalance(player, jewel);
        var remaining = Math.Min(count, balance.Count);
        if (remaining < count && count != MaximumCount)
        {
            await player.ShowLocalizedBlueMessageAsync(nameof(PlayerMessage.JewelBankNotEnoughJewels), balance.Count).ConfigureAwait(false);
        }

        var withdrawn = 0;
        var singleDefinition = FindItem(player, jewel.ItemGroup, jewel.ItemNumber);
        var packDefinition = asPacks && jewel.PackGroup is { } packGroup && jewel.PackNumber is { } packNumber ? FindItem(player, packGroup, packNumber) : null;
        while (remaining > 0)
        {
            var (definition, level, jewelCount) = GetNextItem(jewel, singleDefinition, packDefinition, remaining);
            if (definition is null)
            {
                break;
            }

            var item = player.PersistenceContext.CreateNew<Item>();
            item.Definition = definition;
            item.Level = level;
            item.Durability = definition.Durability;
            if (!await inventory.AddItemAsync(item).ConfigureAwait(false))
            {
                await player.PersistenceContext.DeleteAsync(item).ConfigureAwait(false);
                await player.ShowLocalizedBlueMessageAsync(nameof(PlayerMessage.JewelBankInventoryFull)).ConfigureAwait(false);
                break;
            }

            await player.InvokeViewPlugInAsync<IItemAppearPlugIn>(p => p.ItemAppearAsync(item)).ConfigureAwait(false);
            remaining -= jewelCount;
            withdrawn += jewelCount;
        }

        balance.Count -= withdrawn;
        await ShowBalancesAsync(player, configuration).ConfigureAwait(false);
        return withdrawn;
    }

    /// <summary>
    /// Gets the number of jewels of the item, if it's the jewel or its pack.
    /// </summary>
    /// <param name="jewel">The jewel.</param>
    /// <param name="item">The item.</param>
    /// <returns>The number of jewels; 0 if it's neither the jewel nor its pack.</returns>
    internal static int GetJewelCount(JewelBankJewel jewel, Item item)
    {
        if (item.Definition is not { } definition)
        {
            return 0;
        }

        if (definition.Group == jewel.ItemGroup && definition.Number == jewel.ItemNumber && item.Level == jewel.ItemLevel)
        {
            return 1;
        }

        if (definition.Group == jewel.PackGroup && definition.Number == jewel.PackNumber)
        {
            return (item.Level + 1) * jewel.JewelsPerPackLevel;
        }

        return 0;
    }

    private static (ItemDefinition? Definition, byte Level, int JewelCount) GetNextItem(JewelBankJewel jewel, ItemDefinition? single, ItemDefinition? pack, int remaining)
    {
        if (pack is not null && jewel.JewelsPerPackLevel > 0)
        {
            var level = Math.Min((remaining / jewel.JewelsPerPackLevel) - 1, pack.MaximumItemLevel);
            if (level >= 0)
            {
                return (pack, (byte)level, (level + 1) * jewel.JewelsPerPackLevel);
            }
        }

        return (single, jewel.ItemLevel, 1);
    }

    private static ItemDefinition? FindItem(Player player, byte group, short number) =>
        player.GameContext.Configuration.Items.FirstOrDefault(i => i.Group == group && i.Number == number);

    private static ItemBankBalance GetOrCreateBalance(Player player, JewelBankJewel jewel)
    {
        var account = player.Account!;
        if (FindBalance(account, jewel) is { } balance)
        {
            return balance;
        }

        balance = player.PersistenceContext.CreateNew<ItemBankBalance>();
        balance.ItemGroup = jewel.ItemGroup;
        balance.ItemNumber = jewel.ItemNumber;
        balance.ItemLevel = jewel.ItemLevel;
        account.ItemBankBalances.Add(balance);
        return balance;
    }

    private static ItemBankBalance? FindBalance(Account account, JewelBankJewel jewel) =>
        account.ItemBankBalances.FirstOrDefault(b => b.ItemGroup == jewel.ItemGroup && b.ItemNumber == jewel.ItemNumber && b.ItemLevel == jewel.ItemLevel);

    private static int GetBalance(Player player, JewelBankJewel jewel) =>
        player.Account is { } account ? FindBalance(account, jewel)?.Count ?? 0 : 0;

    private static async ValueTask ShowBalancesAsync(Player player, JewelBankConfiguration configuration)
    {
        var balances = configuration.Jewels.Select(j => (j, GetBalance(player, j))).ToList();
        await player.InvokeViewPlugInAsync<IJewelBankViewPlugIn>(p => p.ShowBalancesAsync(balances)).ConfigureAwait(false);
    }

    private static async ValueTask<JewelBankConfiguration?> GetConfigurationAsync(Player player)
    {
        if (player.GameContext.FeaturePlugIns.GetPlugIn<JewelBankFeaturePlugIn>()?.Configuration is not { } configuration)
        {
            await player.ShowLocalizedBlueMessageAsync(nameof(PlayerMessage.JewelBankDisabled)).ConfigureAwait(false);
            return null;
        }

        if (player.PlayerState.CurrentState != PlayerState.EnteredWorld || player.Account is null)
        {
            await player.ShowLocalizedBlueMessageAsync(nameof(PlayerMessage.JewelBankNotPossibleNow)).ConfigureAwait(false);
            return null;
        }

        return configuration;
    }

    private static async ValueTask<(JewelBankConfiguration Configuration, JewelBankJewel Jewel)?> GetJewelAsync(Player player, byte jewelId)
    {
        if (await GetConfigurationAsync(player).ConfigureAwait(false) is not { } configuration)
        {
            return null;
        }

        if (configuration.Jewels.ElementAtOrDefault(jewelId) is not { } jewel)
        {
            await player.ShowLocalizedBlueMessageAsync(nameof(PlayerMessage.JewelBankUnknownJewel), jewelId).ConfigureAwait(false);
            return null;
        }

        return (configuration, jewel);
    }
}
