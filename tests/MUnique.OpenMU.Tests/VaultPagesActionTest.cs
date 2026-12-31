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
using MUnique.OpenMU.GameServer.RemoteView.Vault;
using MUnique.OpenMU.Network.Packets.ServerToClient;
using MUnique.OpenMU.DataModel;
using BasicModel = MUnique.OpenMU.Persistence.BasicModel;

/// <summary>
/// Tests the <see cref="VaultPagesAction"/>.
/// </summary>
[TestFixture]
public class VaultPagesActionTest
{
    /// <summary>
    /// Tests that switching to the second page opens a new, empty page, and that each page keeps its own zen.
    /// </summary>
    [Test]
    public async ValueTask EachPageKeepsItsOwnZenAsync()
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
            Assert.That(player.Vault.ItemStorage.Money, Is.EqualTo(0));
            Assert.That(firstPage.Money, Is.EqualTo(1000));
        });
    }

    /// <summary>
    /// Tests that opening the vault again leaves the zen of the other pages where it is.
    /// </summary>
    [Test]
    public async ValueTask OpeningLeavesTheZenOfTheOtherPagesAsync()
    {
        var player = await CreatePlayerWithOpenedVaultAsync().ConfigureAwait(false);
        player.Account!.Vault!.Money = 500;
        await VaultPagesAction.SwitchPageAsync(player, 2).ConfigureAwait(false);
        player.TryAddMoney(300);
        Assert.That(player.TryDepositVaultMoney(300), Is.True);

        player.Vault = new Storage(InventoryConstants.WarehouseSize, player.Account.Vault);
        await VaultPagesAction.OnVaultOpenedAsync(player).ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(VaultPagesAction.GetOpenedPage(player), Is.EqualTo(1));
            Assert.That(player.Account.Vault.Money, Is.EqualTo(500));
            Assert.That(player.Account.VaultPages.Single().Storage!.Money, Is.EqualTo(300));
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

    /// <summary>
    /// Tests that a page above the page count which only keeps zen can be opened to withdraw it, but takes no more.
    /// </summary>
    [Test]
    public async ValueTask ZenAboveThePageCountCanOnlyBeWithdrawnAsync()
    {
        var player = await CreatePlayerWithOpenedVaultAsync().ConfigureAwait(false);
        player.Money = 100;
        player.Account!.VaultPages.Add(new BasicModel.AccountVaultPage { Number = 5, Storage = new BasicModel.ItemStorage { Money = 700 } });

        await VaultPagesAction.SwitchPageAsync(player, 5).ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(VaultPagesAction.GetOpenedPage(player), Is.EqualTo(5));
            Assert.That(player.TryDepositVaultMoney(100), Is.False);
            Assert.That(player.TryTakeVaultMoney(700), Is.True);
            Assert.That(player.Money, Is.EqualTo(800));
            Assert.That(player.Vault!.ItemStorage.Money, Is.EqualTo(0));
        });
    }

    /// <summary>
    /// Tests that the client gets the zen of the opened page, and not always the one of the first page.
    /// </summary>
    [Test]
    public async ValueTask SendsTheZenOfTheOpenedPageAsync()
    {
        var (player, output) = PlayerTestHelper.CreateRemotePlayer();
        player.Account = new BasicModel.Account { Vault = new BasicModel.ItemStorage { Money = 1000 } };
        player.Vault = new Storage(InventoryConstants.WarehouseSize, new BasicModel.ItemStorage { Money = 300 });

        await new UpdateVaultMoneyPlugIn(player).UpdateVaultMoneyAsync(true).ConfigureAwait(false);

        VaultMoneyUpdate packet = output.ToArray().AsMemory();
        Assert.That(packet.VaultMoney, Is.EqualTo(300));
    }

    private static async ValueTask<Player> CreatePlayerWithOpenedVaultAsync()
    {
        var player = await PlayerTestHelper.CreatePlayerAsync().ConfigureAwait(false);
        await player.PlayerState.TryAdvanceToAsync(PlayerState.EnteredWorld).ConfigureAwait(false);
        player.GameContext.FeaturePlugIns.AddPlugIn(new VaultPagesFeaturePlugIn { Configuration = new VaultPagesConfiguration() }, true);
        player.GameContext.Configuration.MaximumInventoryMoney = int.MaxValue;
        player.GameContext.Configuration.MaximumVaultMoney = int.MaxValue;
        player.Account!.Vault = new BasicModel.ItemStorage();
        player.OpenedNpc = new NonPlayerCharacter(null!, new MonsterDefinition { NpcWindow = NpcWindow.VaultStorage }, null!);
        await player.PlayerState.TryAdvanceToAsync(PlayerState.NpcDialogOpened).ConfigureAwait(false);
        player.Vault = new Storage(InventoryConstants.WarehouseSize, player.Account.Vault);
        await VaultPagesAction.OnVaultOpenedAsync(player).ConfigureAwait(false);
        return player;
    }
}
