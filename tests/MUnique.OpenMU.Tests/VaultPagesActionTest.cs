// <copyright file="VaultPagesActionTest.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Tests;

using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.DataModel.Configuration.Items;
using MUnique.OpenMU.DataModel.Entities;
using MUnique.OpenMU.GameLogic;
using MUnique.OpenMU.GameLogic.NPC;
using MUnique.OpenMU.GameLogic.VaultPages;
using MUnique.OpenMU.DataModel;
using BasicModel = MUnique.OpenMU.Persistence.BasicModel;

/// <summary>
/// Tests the <see cref="VaultPagesAction"/>.
/// </summary>
[TestFixture]
public class VaultPagesActionTest
{
    /// <summary>
    /// Tests that switching to the second page opens a new, empty page and takes the zen of the vault along.
    /// </summary>
    [Test]
    public async ValueTask SwitchesToANewPageWithTheZenAsync()
    {
        var player = await CreatePlayerWithOpenedVaultAsync().ConfigureAwait(false);
        var firstPage = player.Account!.Vault!;
        firstPage.Money = 1000;

        await VaultPagesAction.SwitchPageAsync(player, 2).ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(VaultPagesAction.GetOpenedPage(player), Is.EqualTo(2));
            Assert.That(player.Vault!.ItemStorage, Is.Not.SameAs(firstPage));
            Assert.That(player.Account.VaultPages.Single().Number, Is.EqualTo(2));
            Assert.That(player.Vault.ItemStorage.Money, Is.EqualTo(1000));
            Assert.That(firstPage.Money, Is.EqualTo(0));
        });
    }

    /// <summary>
    /// Tests that opening the vault again moves the zen of all pages to the first one.
    /// </summary>
    [Test]
    public async ValueTask OpeningMovesTheZenToTheFirstPageAsync()
    {
        var player = await CreatePlayerWithOpenedVaultAsync().ConfigureAwait(false);
        player.Account!.Vault!.Money = 500;
        await VaultPagesAction.SwitchPageAsync(player, 2).ConfigureAwait(false);

        player.Vault = new Storage(InventoryConstants.WarehouseSize, player.Account.Vault);
        await VaultPagesAction.OnVaultOpenedAsync(player).ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(VaultPagesAction.GetOpenedPage(player), Is.EqualTo(1));
            Assert.That(player.Account.Vault.Money, Is.EqualTo(500));
            Assert.That(player.Account.VaultPages.Single().Storage!.Money, Is.EqualTo(0));
        });
    }

    /// <summary>
    /// Tests that a page above the page count can't be opened.
    /// </summary>
    [Test]
    public async ValueTask DoesNotOpenAPageAboveThePageCountAsync()
    {
        var player = await CreatePlayerWithOpenedVaultAsync().ConfigureAwait(false);

        await VaultPagesAction.SwitchPageAsync(player, 3).ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(VaultPagesAction.GetOpenedPage(player), Is.EqualTo(1));
            Assert.That(player.Account!.VaultPages, Is.Empty);
        });
    }

    /// <summary>
    /// Tests that a page above the page count which still keeps items, e.g. after the VIP ended, can be opened,
    /// but only to withdraw its items.
    /// </summary>
    [Test]
    public async ValueTask PageWithItemsAboveThePageCountIsWithdrawOnlyAsync()
    {
        var player = await CreatePlayerWithOpenedVaultAsync().ConfigureAwait(false);
        var storage = new BasicModel.ItemStorage();
        storage.Items.Add(new BasicModel.Item { Definition = new BasicModel.ItemDefinition { Width = 1, Height = 1 }, ItemSlot = 0 });
        player.Account!.VaultPages.Add(new BasicModel.AccountVaultPage { Number = 5, Storage = storage });

        await VaultPagesAction.SwitchPageAsync(player, 5).ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(VaultPagesAction.GetOpenedPage(player), Is.EqualTo(5));
            Assert.That(player.Vault!.ItemStorage, Is.SameAs(storage));
            Assert.That(VaultPagesAction.IsWithdrawOnly(player), Is.True);
        });
    }

    private static async ValueTask<Player> CreatePlayerWithOpenedVaultAsync()
    {
        var player = await PlayerTestHelper.CreatePlayerAsync().ConfigureAwait(false);
        await player.PlayerState.TryAdvanceToAsync(PlayerState.EnteredWorld).ConfigureAwait(false);
        player.GameContext.FeaturePlugIns.AddPlugIn(new VaultPagesFeaturePlugIn { Configuration = new VaultPagesConfiguration() }, true);
        player.Account!.Vault = new BasicModel.ItemStorage();
        player.OpenedNpc = new NonPlayerCharacter(null!, new MonsterDefinition { NpcWindow = NpcWindow.VaultStorage }, null!);
        await player.PlayerState.TryAdvanceToAsync(PlayerState.NpcDialogOpened).ConfigureAwait(false);
        player.Vault = new Storage(InventoryConstants.WarehouseSize, player.Account.Vault);
        await VaultPagesAction.OnVaultOpenedAsync(player).ConfigureAwait(false);
        return player;
    }
}
