// <copyright file="ItemConsistencyTest.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Tests;

using System.Threading;
using MUnique.OpenMU.AttributeSystem;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.DataModel.Configuration.Items;
using MUnique.OpenMU.DataModel.Entities;
using MUnique.OpenMU.GameLogic;
using MUnique.OpenMU.GameLogic.Attributes;
using MUnique.OpenMU.GameLogic.NPC;
using MUnique.OpenMU.GameLogic.PlayerActions.Items;
using MUnique.OpenMU.GameLogic.PlayerActions.Trade;
using MUnique.OpenMU.Pathfinding;

/// <summary>
/// Tests that items and zen stay consistent with the inventory backup of a trade or a crafting dialog.
/// </summary>
[TestFixture]
public class ItemConsistencyTest
{
    private const byte FirstSlot = 20;
    private const byte SecondSlot = 21;
    private const byte ThirdSlot = 22;
    private const int StartMoney = 1_000_000;

    private readonly ItemDefinition _stackDefinition = new Persistence.BasicModel.ItemDefinition { Number = 1, Group = 14, Width = 1, Height = 1, Durability = 255 };

    private readonly ItemDefinition _itemDefinition = new Persistence.BasicModel.ItemDefinition { Number = 1, Group = 0, Width = 1, Height = 1, Durability = 20, Value = 9000 };

    /// <summary>
    /// Stacking items during a trade and cancelling it must not bring back the stacked item.
    /// </summary>
    [Test]
    public async ValueTask StackDuringCancelledTradeKeepsTheAmountAsync()
    {
        var (trader, partner) = await CreatePlayersAsync().ConfigureAwait(false);
        await this.AddAsync(trader, FirstSlot, this._stackDefinition, 5).ConfigureAwait(false);
        await this.AddAsync(trader, SecondSlot, this._stackDefinition, 5).ConfigureAwait(false);
        await OpenTradeAsync(trader, partner).ConfigureAwait(false);

        await new MoveItemAction().MoveItemAsync(trader, FirstSlot, Storages.Inventory, SecondSlot, Storages.Inventory).ConfigureAwait(false);
        await new TradeCancelAction().CancelTradeAsync(trader).ConfigureAwait(false);

        Assert.That(trader.Inventory!.Items.Sum(i => i.Durability), Is.EqualTo(10));
    }

    /// <summary>
    /// Stacking items while the crafting dialog is open and leaving the game must not bring back the stacked item.
    /// </summary>
    [Test]
    public async ValueTask StackDuringCraftingDialogKeepsTheAmountOnDisconnectAsync()
    {
        var (player, _) = await CreatePlayersAsync().ConfigureAwait(false);
        await this.AddAsync(player, FirstSlot, this._stackDefinition, 5).ConfigureAwait(false);
        await this.AddAsync(player, SecondSlot, this._stackDefinition, 5).ConfigureAwait(false);
        await this.AddAsync(player, ThirdSlot, this._itemDefinition, 20).ConfigureAwait(false);
        var inventory = player.Inventory!;
        await OpenNpcAsync(player, new Persistence.BasicModel.MonsterDefinition { NpcWindow = NpcWindow.ChaosMachine }).ConfigureAwait(false);
        player.BackupInventory = new BackupItemStorage(inventory.ItemStorage);

        var move = new MoveItemAction();
        await move.MoveItemAsync(player, ThirdSlot, Storages.Inventory, 0, Storages.ChaosMachine).ConfigureAwait(false);
        await move.MoveItemAsync(player, FirstSlot, Storages.Inventory, SecondSlot, Storages.Inventory).ConfigureAwait(false);
        await player.DisconnectAsync().ConfigureAwait(false);

        Assert.That(inventory.Items.Where(i => i.Definition == this._stackDefinition).Sum(i => i.Durability), Is.EqualTo(10));
        Assert.That(inventory.GetItem(ThirdSlot)?.Definition, Is.SameAs(this._itemDefinition));
    }

    /// <summary>
    /// A trade ends when one of the traders dies, so that the backup of it can't bring back an item which was dropped afterwards.
    /// </summary>
    [Test]
    public async ValueTask DroppedItemDoesNotComeBackAfterDeathInTradeAsync()
    {
        var (trader, partner) = await CreatePlayersAsync().ConfigureAwait(false);
        var item = await this.AddAsync(trader, FirstSlot, this._itemDefinition, 20).ConfigureAwait(false);
        var inventory = trader.Inventory!;
        await OpenTradeAsync(trader, partner).ConfigureAwait(false);

        // Without killer and gate, only the death itself matters here.
        await trader.KillInstantlyAsync().ConfigureAwait(false);
        Assert.That(trader.PlayerState.CurrentState, Is.EqualTo(PlayerState.Dead));
        await trader.PlayerState.TryAdvanceToAsync(PlayerState.EnteredWorld).ConfigureAwait(false);
        trader.IsAlive = true;
        await new DropItemAction().DropItemAsync(trader, FirstSlot, trader.Position).ConfigureAwait(false);
        Assert.That(inventory.Items, Does.Not.Contain(item));
        await trader.RemoveFromGameAsync().ConfigureAwait(false);

        Assert.That(inventory.Items, Does.Not.Contain(item));
        Assert.That(partner.PlayerState.CurrentState, Is.EqualTo(PlayerState.EnteredWorld));
        Assert.That(partner.TradingPartner, Is.Null);
    }

    /// <summary>
    /// An item which was sold to a merchant during a trade must not come back when it's cancelled.
    /// </summary>
    [Test]
    public async ValueTask SoldItemDoesNotComeBackAfterCancelledTradeAsync()
    {
        var (trader, partner) = await CreatePlayersAsync().ConfigureAwait(false);
        var item = await this.AddAsync(trader, FirstSlot, this._itemDefinition, 20).ConfigureAwait(false);
        await OpenTradeAsync(trader, partner).ConfigureAwait(false);

        // The merchant of a dialog which was left without closing it.
        trader.OpenedNpc = CreateNpc(trader, new Persistence.BasicModel.MonsterDefinition { MerchantStore = new Persistence.BasicModel.ItemStorage() });
        var sold = await new SellItemToNpcAction().SellItemAsync(trader, FirstSlot).ConfigureAwait(false);
        await new TradeCancelAction().CancelTradeAsync(trader).ConfigureAwait(false);

        Assert.That(trader.Inventory!.Items.Contains(item), Is.Not.EqualTo(sold));
        Assert.That(trader.Money > StartMoney, Is.EqualTo(sold));
    }

    /// <summary>
    /// Going back to the character selection ends the trade for both traders.
    /// </summary>
    [Test]
    public async ValueTask LeavingTheGameEndsTheTradeAsync()
    {
        var (trader, partner) = await CreatePlayersAsync().ConfigureAwait(false);
        var item = await this.AddAsync(trader, FirstSlot, this._itemDefinition, 20).ConfigureAwait(false);
        var partnerItem = await this.AddAsync(partner, FirstSlot, this._itemDefinition, 20).ConfigureAwait(false);
        var inventory = trader.Inventory!;
        await OpenTradeAsync(trader, partner).ConfigureAwait(false);
        var move = new MoveItemAction();
        await move.MoveItemAsync(trader, FirstSlot, Storages.Inventory, 0, Storages.Trade).ConfigureAwait(false);
        await move.MoveItemAsync(partner, FirstSlot, Storages.Inventory, 0, Storages.Trade).ConfigureAwait(false);

        await trader.RemoveFromGameAsync().ConfigureAwait(false);

        Assert.That(inventory.GetItem(FirstSlot), Is.SameAs(item));
        Assert.That(partner.Inventory!.GetItem(FirstSlot), Is.SameAs(partnerItem));
        Assert.That(partner.TradingPartner, Is.Null);
        Assert.That(trader.TradingPartner, Is.Null);
        Assert.That(partner.PlayerState.CurrentState, Is.EqualTo(PlayerState.EnteredWorld));
    }

    /// <summary>
    /// When the items of the first trader fit but those of the second one don't, everything goes back to its owner.
    /// </summary>
    [Test]
    public async ValueTask FailedTradeGivesBackTheItemsOfBothAsync()
    {
        var (trader, partner) = await CreatePlayersAsync().ConfigureAwait(false);
        var big = new Persistence.BasicModel.ItemDefinition { Number = 2, Width = 2, Height = 4, Durability = 20 };
        var small = await this.AddAsync(trader, FirstSlot, this._itemDefinition, 20).ConfigureAwait(false);
        var bigItem = await this.AddAsync(partner, 12, big, 20).ConfigureAwait(false);
        while (await trader.Inventory!.AddItemAsync(this.CreateItem(this._itemDefinition, 20)).ConfigureAwait(false))
        {
            // fill the inventory
        }

        await OpenTradeAsync(trader, partner).ConfigureAwait(false);
        var move = new MoveItemAction();
        await move.MoveItemAsync(trader, FirstSlot, Storages.Inventory, 0, Storages.Trade).ConfigureAwait(false);
        await move.MoveItemAsync(partner, 12, Storages.Inventory, 0, Storages.Trade).ConfigureAwait(false);
        var button = new TradeButtonAction();
        await button.TradeButtonChangedAsync(trader, GameLogic.Views.Trade.TradeButtonState.Checked).ConfigureAwait(false);
        await button.TradeButtonChangedAsync(partner, GameLogic.Views.Trade.TradeButtonState.Checked).ConfigureAwait(false);

        Assert.That(trader.Inventory.GetItem(FirstSlot), Is.SameAs(small));
        Assert.That(partner.Inventory!.GetItem(12), Is.SameAs(bigItem));
        Assert.That(partner.Inventory.Items.Count(), Is.EqualTo(1));
        Assert.That(trader.Inventory.Items, Does.Not.Contain(bigItem));
    }

    /// <summary>
    /// When both traders confirm at the same time, the trade is finished exactly once and doesn't block.
    /// </summary>
    [Test]
    public async Task SimultaneousConfirmationFinishesOnceAsync()
    {
        for (var i = 0; i < 25; i++)
        {
            var (trader, partner) = await CreatePlayersAsync().ConfigureAwait(false);
            var item = await this.AddAsync(trader, FirstSlot, this._itemDefinition, 20).ConfigureAwait(false);
            await OpenTradeAsync(trader, partner).ConfigureAwait(false);
            await new MoveItemAction().MoveItemAsync(trader, FirstSlot, Storages.Inventory, 0, Storages.Trade).ConfigureAwait(false);
            await new TradeMoneyAction().TradeMoneyAsync(partner, 1000).ConfigureAwait(false);

            using var start = new Barrier(2);
            Task PressAsync(Player player) => Task.Run(async () =>
            {
                start.SignalAndWait();
                await new TradeButtonAction().TradeButtonChangedAsync(player, GameLogic.Views.Trade.TradeButtonState.Checked).ConfigureAwait(false);
            });

            await Task.WhenAll(PressAsync(trader), PressAsync(partner)).WaitAsync(TimeSpan.FromSeconds(10)).ConfigureAwait(false);

            Assert.That(partner.Inventory!.Items, Does.Contain(item));
            Assert.That(trader.Inventory!.Items, Does.Not.Contain(item));
            Assert.That(trader.Money, Is.EqualTo(StartMoney + 1000));
            Assert.That(partner.Money, Is.EqualTo(StartMoney - 1000));
        }
    }

    /// <summary>
    /// Items which don't fit into the inventory don't affect the equipped items.
    /// </summary>
    [Test]
    public async ValueTask FailedTakeKeepsEquippedItemsAsync()
    {
        var (player, _) = await CreatePlayersAsync().ConfigureAwait(false);
        var equipped = await this.AddAsync(player, 0, this._itemDefinition, 20).ConfigureAwait(false);
        while (await player.Inventory!.AddItemAsync(this.CreateItem(this._itemDefinition, 20)).ConfigureAwait(false))
        {
            // fill the inventory
        }

        var added = this.CreateItem(this._itemDefinition, 20);
        await player.TemporaryStorage!.AddItemAsync(0, added).ConfigureAwait(false);

        Assert.That(await player.Inventory.TryTakeAllAsync(player.TemporaryStorage).ConfigureAwait(false), Is.False);
        Assert.That(player.Inventory.GetItem(0), Is.SameAs(equipped));
        Assert.That(player.TemporaryStorage.GetItem(0), Is.SameAs(added));
    }

    /// <summary>
    /// An item which is moved onto itself isn't stacked, which would remove it.
    /// </summary>
    [Test]
    public async ValueTask StackOntoItselfKeepsTheItemAsync()
    {
        var (player, _) = await CreatePlayersAsync().ConfigureAwait(false);
        var item = await this.AddAsync(player, FirstSlot, this._stackDefinition, 5).ConfigureAwait(false);

        await new MoveItemAction().MoveItemAsync(player, FirstSlot, Storages.Inventory, FirstSlot, Storages.Inventory).ConfigureAwait(false);

        Assert.That(player.Inventory!.GetItem(FirstSlot), Is.SameAs(item));
        Assert.That(item.Durability, Is.EqualTo(5));
    }

    /// <summary>
    /// The npc of a dialog, which was left without closing it, can't be used during a trade.
    /// </summary>
    [Test]
    public async ValueTask TradeEndsTheDialogOfTheNpcAsync()
    {
        var (trader, partner) = await CreatePlayersAsync().ConfigureAwait(false);
        await this.AddAsync(trader, FirstSlot, this._itemDefinition, 20).ConfigureAwait(false);
        trader.OpenedNpc = CreateNpc(trader, new Persistence.BasicModel.MonsterDefinition { MerchantStore = new Persistence.BasicModel.ItemStorage() });

        await OpenTradeAsync(trader, partner).ConfigureAwait(false);

        Assert.That(await new SellItemToNpcAction().SellItemAsync(trader, FirstSlot).ConfigureAwait(false), Is.False);
        Assert.That(trader.Money, Is.EqualTo(StartMoney));
    }

    /// <summary>
    /// A player with an open dialog or an unanswered request isn't immortal.
    /// </summary>
    [Test]
    public async ValueTask OpenDialogDoesNotPreventDeathAsync([Values("npc", "party", "guild", "traderequest", "tradebutton")] string kind)
    {
        var (player, partner) = await CreatePlayersAsync().ConfigureAwait(false);
        switch (kind)
        {
            case "npc":
                await OpenNpcAsync(player, new Persistence.BasicModel.MonsterDefinition { NpcWindow = NpcWindow.VaultStorage }).ConfigureAwait(false);
                break;
            case "party":
                await player.PlayerState.TryAdvanceToAsync(PlayerState.PartyRequest).ConfigureAwait(false);
                break;
            case "guild":
                await player.PlayerState.TryAdvanceToAsync(PlayerState.GuildRequest).ConfigureAwait(false);
                break;
            case "traderequest":
                await new TradeRequestAction().RequestTradeAsync(player, partner).ConfigureAwait(false);
                break;
            default:
                await OpenTradeAsync(player, partner).ConfigureAwait(false);
                await player.PlayerState.TryAdvanceToAsync(PlayerState.TradeButtonPressed).ConfigureAwait(false);
                break;
        }

        await player.KillInstantlyAsync().ConfigureAwait(false);

        Assert.That(player.IsAlive, Is.False);
        Assert.That(player.PlayerState.CurrentState, Is.EqualTo(PlayerState.Dead));
        Assert.That(player.OpenedNpc, Is.Null);
        Assert.That(player.TradingPartner, Is.Null);
    }

    private static async ValueTask<(Player Trader, Player Partner)> CreatePlayersAsync()
    {
        var gameContext = GameContextTestHelper.CreateGameContext();
        gameContext.Configuration.MaximumInventoryMoney = int.MaxValue;
        foreach (var map in gameContext.Configuration.Maps)
        {
            map.ExitGates.Add(new Persistence.BasicModel.ExitGate { Map = map, IsSpawnGate = true, X1 = 100, X2 = 100, Y1 = 100, Y2 = 100 });
        }

        var players = new Player[2];
        for (var i = 0; i < players.Length; i++)
        {
            players[i] = await PlayerTestHelper.CreatePlayerAsync(gameContext).ConfigureAwait(false);
            players[i].Attributes![Stats.Level] = 10;
            players[i].Money = StartMoney;
        }

        return (players[0], players[1]);
    }

    private static async ValueTask OpenTradeAsync(Player requester, Player accepter)
    {
        Assert.That(await new TradeRequestAction().RequestTradeAsync(requester, accepter).ConfigureAwait(false), Is.True);
        await new TradeAcceptAction().HandleTradeAcceptAsync(accepter, true).ConfigureAwait(false);
        Assert.That(requester.PlayerState.CurrentState, Is.EqualTo(PlayerState.TradeOpened));
    }

    private static async ValueTask OpenNpcAsync(Player player, MonsterDefinition definition)
    {
        await player.PlayerState.TryAdvanceToAsync(PlayerState.NpcDialogOpened).ConfigureAwait(false);
        player.OpenedNpc = CreateNpc(player, definition);
    }

    private static NonPlayerCharacter CreateNpc(Player player, MonsterDefinition definition)
    {
        return new NonPlayerCharacter(new MonsterSpawnArea(), definition, player.CurrentMap!);
    }

    private Item CreateItem(ItemDefinition definition, double durability)
    {
        return new Persistence.BasicModel.Item { Definition = definition, Durability = durability };
    }

    private async ValueTask<Item> AddAsync(Player player, byte slot, ItemDefinition definition, double durability)
    {
        var item = this.CreateItem(definition, durability);
        Assert.That(await player.Inventory!.AddItemAsync(slot, item).ConfigureAwait(false), Is.True);
        return item;
    }
}
