// <copyright file="VaultPagesAction.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.VaultPages;

using System.Runtime.CompilerServices;
using MUnique.OpenMU.GameLogic.Attributes;
using MUnique.OpenMU.GameLogic.Views.NPC;
using MUnique.OpenMU.GameLogic.Views.Vault;
using MUnique.OpenMU.GameLogic.WaitingItems;

/// <summary>
/// The action to switch the page of the vault, see <see cref="VaultPagesFeaturePlugIn"/>.
/// </summary>
/// <remarks>
/// The first page is <see cref="Account.Vault"/>, the others are <see cref="Account.VaultPages"/>.
/// The zen of the vault is kept on the opened page: switching the page moves it to the new one, and opening the
/// vault moves the zen of all pages to the first one, so that the account has the same zen on every page.
/// </remarks>
public static class VaultPagesAction
{
    private static readonly ConditionalWeakTable<Player, StrongBox<byte>> OpenedPages = new();

    /// <summary>
    /// Gets the number of the opened page of the vault, starting at 1.
    /// </summary>
    /// <param name="player">The player.</param>
    /// <returns>The number of the opened page.</returns>
    public static byte GetOpenedPage(Player player)
    {
        return OpenedPages.TryGetValue(player, out var page) ? page.Value : (byte)1;
    }

    /// <summary>
    /// Determines whether the opened page of the vault only allows to withdraw items, because it's above the
    /// number of pages of the account, e.g. after its VIP ended.
    /// </summary>
    /// <param name="player">The player.</param>
    /// <returns><c>true</c>, if items can't be stored on the opened page.</returns>
    public static bool IsWithdrawOnly(Player player)
    {
        return GetConfiguration(player) is { } configuration
               && GetOpenedPage(player) > GetUsablePageCount(player, configuration);
    }

    /// <summary>
    /// Is called after the vault was opened at its first page: moves the zen of all pages to it and shows the pages.
    /// </summary>
    /// <param name="player">The player.</param>
    public static async ValueTask OnVaultOpenedAsync(Player player)
    {
        OpenedPages.AddOrUpdate(player, new StrongBox<byte>(1));
        if (GetConfiguration(player) is not { } configuration
            || player.Account is not { Vault: { } firstPage } account)
        {
            return;
        }

        foreach (var page in account.VaultPages)
        {
            if (page.Storage is { Money: > 0 } storage)
            {
                firstPage.Money += storage.Money;
                storage.Money = 0;
            }
        }

        await ShowPagesAsync(player, configuration).ConfigureAwait(false);
    }

    /// <summary>
    /// Switches the opened vault to another page.
    /// </summary>
    /// <param name="player">The player.</param>
    /// <param name="pageNumber">The number of the page, starting at 1.</param>
    public static async ValueTask SwitchPageAsync(Player player, byte pageNumber)
    {
        if (GetConfiguration(player) is not { } configuration
            || player.Account is not { Vault: { } firstPage } account
            || player.Vault is not { } openedVault
            || player.PlayerState.CurrentState != PlayerState.NpcDialogOpened
            || player.OpenedNpc?.Definition.NpcWindow != NpcWindow.VaultStorage
            || player.TradingPartner is not null
            || pageNumber < 1
            || pageNumber > GetPageCount(player, configuration))
        {
            return;
        }

        var targetStorage = pageNumber == 1 ? firstPage : GetOrCreatePage(player, account, pageNumber);
        if (!ReferenceEquals(targetStorage, openedVault.ItemStorage))
        {
            targetStorage.Money += openedVault.ItemStorage.Money;
            openedVault.ItemStorage.Money = 0;
            var size = account.IsVaultExtended ? InventoryConstants.WarehouseSize * 2 : InventoryConstants.WarehouseSize;
            player.Vault = new Storage(size, 0, 0, targetStorage, player.PutAsideWhenLoaded(player.SelectedCharacter!));
        }

        OpenedPages.AddOrUpdate(player, new StrongBox<byte>(pageNumber));
        await player.PersistenceContext.SaveChangesAsync().ConfigureAwait(false);
        // Only the items and the zen of the page: opening the vault window again would make the client close
        // it first, which ends the vault dialog at the server.
        var items = player.Vault.ItemStorage.Items;
        await player.InvokeViewPlugInAsync<IShowMerchantStoreItemListPlugIn>(p => p.ShowMerchantStoreItemListAsync(items, StoreKind.Normal)).ConfigureAwait(false);
        await player.InvokeViewPlugInAsync<IUpdateVaultMoneyPlugIn>(p => p.UpdateVaultMoneyAsync(true)).ConfigureAwait(false);
        await ShowPagesAsync(player, configuration).ConfigureAwait(false);
    }

    private static VaultPagesConfiguration? GetConfiguration(Player player)
    {
        return player.GameContext.FeaturePlugIns.GetPlugIn<VaultPagesFeaturePlugIn>()?.Configuration;
    }

    private static int GetUsablePageCount(Player player, VaultPagesConfiguration configuration)
    {
        var count = (player.Attributes?[Stats.IsVip] ?? 0) > 0 ? configuration.VipPageCount : configuration.FreePageCount;
        return Math.Max(1, (int)count);
    }

    /// <summary>
    /// Gets the number of pages which can be opened: the usable ones and those above which still keep items.
    /// </summary>
    private static int GetPageCount(Player player, VaultPagesConfiguration configuration)
    {
        var highestPageWithItems = player.Account?.VaultPages
            .Where(p => p.Storage?.Items.Count > 0)
            .Select(p => (int)p.Number)
            .DefaultIfEmpty(1)
            .Max() ?? 1;
        return Math.Min(byte.MaxValue, Math.Max(GetUsablePageCount(player, configuration), highestPageWithItems));
    }

    private static ItemStorage GetOrCreatePage(Player player, Account account, byte pageNumber)
    {
        var page = account.VaultPages.FirstOrDefault(p => p.Number == pageNumber);
        if (page is null)
        {
            page = player.PersistenceContext.CreateNew<AccountVaultPage>();
            page.Number = pageNumber;
            account.VaultPages.Add(page);
        }

        page.Storage ??= player.PersistenceContext.CreateNew<ItemStorage>();
        return page.Storage;
    }

    private static async ValueTask ShowPagesAsync(Player player, VaultPagesConfiguration configuration)
    {
        var page = GetOpenedPage(player);
        var pageCount = (byte)GetPageCount(player, configuration);
        var usablePageCount = (byte)Math.Min(byte.MaxValue, GetUsablePageCount(player, configuration));
        await player.InvokeViewPlugInAsync<IShowVaultPagesPlugIn>(p => p.ShowVaultPagesAsync(page, pageCount, usablePageCount)).ConfigureAwait(false);
    }
}
