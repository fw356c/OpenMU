// <copyright file="TradeCoinsTest.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Tests;

using Moq;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.DataModel.Configuration.Items;
using MUnique.OpenMU.DataModel.Entities;
using MUnique.OpenMU.GameLogic;
using MUnique.OpenMU.GameLogic.PlayerActions.Items;
using MUnique.OpenMU.GameLogic.PlayerActions.Trade;
using MUnique.OpenMU.GameLogic.PlayerShopCurrencies;
using MUnique.OpenMU.GameLogic.Views.Trade;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// Tests for account coins which are offered in a trade.
/// </summary>
[TestFixture]
public class TradeCoinsTest
{
    private const int StartBalance = 1000;

    /// <summary>
    /// Tests that the coins stay in the account during the trade, and change the account when it's finished.
    /// </summary>
    [Test]
    public async ValueTask CoinsAreTransferredWhenTheTradeIsFinishedAsync()
    {
        var (giver, receiver) = await OpenTradeAsync().ConfigureAwait(false);

        await new TradeCoinsAction().OfferCoinsAsync(giver, CashShopCoinType.WCoinC, 300).ConfigureAwait(false);

        Assert.That(giver.Account!.WCoinC, Is.EqualTo(StartBalance));
        Mock.Get(giver.ViewPlugIns.GetPlugIn<IShowTradeCoinsPlugIn>()!).Verify(v => v.ShowTradeCoinsAsync(true, CashShopCoinType.WCoinC, 300), Times.Once);
        Mock.Get(receiver.ViewPlugIns.GetPlugIn<IShowTradeCoinsPlugIn>()!).Verify(v => v.ShowTradeCoinsAsync(false, CashShopCoinType.WCoinC, 300), Times.Once);

        await FinishAsync(giver, receiver).ConfigureAwait(false);

        AssertTradeEnded(giver, receiver);
        Assert.That(giver.Account.WCoinC, Is.EqualTo(StartBalance - 300));
        Assert.That(receiver.Account!.WCoinC, Is.EqualTo(StartBalance + 300));
    }

    /// <summary>
    /// Tests that both traders can offer coins, also the same ones.
    /// </summary>
    /// <param name="partnerCoinType">The type of the coins which the partner offers.</param>
    [TestCase(CashShopCoinType.WCoinC)]
    [TestCase(CashShopCoinType.GoblinPoints)]
    public async ValueTask BothTradersOfferCoinsAsync(CashShopCoinType partnerCoinType)
    {
        var (trader, partner) = await OpenTradeAsync().ConfigureAwait(false);
        var action = new TradeCoinsAction();
        await action.OfferCoinsAsync(trader, CashShopCoinType.WCoinC, StartBalance).ConfigureAwait(false);
        await action.OfferCoinsAsync(partner, partnerCoinType, 100).ConfigureAwait(false);

        await FinishAsync(trader, partner).ConfigureAwait(false);

        var isSameCoin = partnerCoinType == CashShopCoinType.WCoinC;
        Assert.That(trader.Account!.WCoinC, Is.EqualTo(isSameCoin ? 100 : 0));
        Assert.That(partner.Account!.WCoinC, Is.EqualTo((2 * StartBalance) - (isSameCoin ? 100 : 0)));
        Assert.That(trader.Account.GoblinPoints, Is.EqualTo(StartBalance + (isSameCoin ? 0 : 100)));
        Assert.That(partner.Account.GoblinPoints, Is.EqualTo(StartBalance - (isSameCoin ? 0 : 100)));
    }

    /// <summary>
    /// Tests that the last offer counts, and that an amount of 0 takes it back.
    /// </summary>
    /// <param name="lastAmount">The amount of the last offer.</param>
    [TestCase(50)]
    [TestCase(0)]
    public async ValueTask TheLastOfferCountsAsync(int lastAmount)
    {
        var (giver, receiver) = await OpenTradeAsync().ConfigureAwait(false);
        var action = new TradeCoinsAction();
        await action.OfferCoinsAsync(giver, CashShopCoinType.WCoinC, 300).ConfigureAwait(false);
        await action.OfferCoinsAsync(giver, CashShopCoinType.WCoinC, (uint)lastAmount).ConfigureAwait(false);

        await FinishAsync(giver, receiver).ConfigureAwait(false);

        Assert.That(giver.Account!.WCoinC, Is.EqualTo(StartBalance - lastAmount));
        Assert.That(receiver.Account!.WCoinC, Is.EqualTo(StartBalance + lastAmount));
    }

    /// <summary>
    /// Tests that a cancelled trade doesn't change the balances, and that the offer doesn't stay for the next trade.
    /// </summary>
    [Test]
    public async ValueTask CancelledTradeKeepsTheCoinsAsync()
    {
        var (giver, receiver) = await OpenTradeAsync().ConfigureAwait(false);
        await new TradeCoinsAction().OfferCoinsAsync(giver, CashShopCoinType.WCoinC, 300).ConfigureAwait(false);

        await new TradeCancelAction().CancelTradeAsync(receiver).ConfigureAwait(false);

        AssertTradeEnded(giver, receiver);
        AssertBalancesUnchanged(giver, receiver);

        await RequestTradeAsync(giver, receiver).ConfigureAwait(false);
        await FinishAsync(giver, receiver).ConfigureAwait(false);

        AssertTradeEnded(giver, receiver);
        AssertBalancesUnchanged(giver, receiver);
    }

    /// <summary>
    /// Tests that offers which aren't possible are refused, and that the client gets the actual offer again.
    /// </summary>
    /// <param name="coinType">The type of the coins.</param>
    /// <param name="amount">The amount.</param>
    [TestCase(CashShopCoinType.WCoinC, (uint)StartBalance + 1)]
    [TestCase(CashShopCoinType.WCoinC, uint.MaxValue)]
    [TestCase(CashShopCoinType.WCoinP, 1u)]
    public async ValueTask ImpossibleOffersAreRefusedAsync(CashShopCoinType coinType, uint amount)
    {
        var (giver, receiver) = await OpenTradeAsync().ConfigureAwait(false);
        var action = new TradeCoinsAction();
        await action.OfferCoinsAsync(giver, CashShopCoinType.WCoinC, 10).ConfigureAwait(false);

        await action.OfferCoinsAsync(giver, coinType, amount).ConfigureAwait(false);

        Assert.That(giver.TradingCoins, Is.EqualTo(new TradeCoinOffer(CashShopCoinType.WCoinC, 10)));
        Mock.Get(giver.ViewPlugIns.GetPlugIn<IShowTradeCoinsPlugIn>()!).Verify(v => v.ShowTradeCoinsAsync(true, CashShopCoinType.WCoinC, 10), Times.Exactly(2));
        Mock.Get(receiver.ViewPlugIns.GetPlugIn<IShowTradeCoinsPlugIn>()!).Verify(v => v.ShowTradeCoinsAsync(false, It.IsAny<CashShopCoinType>(), It.IsAny<int>()), Times.Once);
    }

    /// <summary>
    /// Tests that a changed offer takes the confirmation of the partner back, and that a confirmed offer can't be changed.
    /// </summary>
    [Test]
    public async ValueTask ChangedOfferNeedsNewConfirmationAsync()
    {
        var (giver, receiver) = await OpenTradeAsync().ConfigureAwait(false);
        var coins = new TradeCoinsAction();
        var button = new TradeButtonAction();
        await coins.OfferCoinsAsync(giver, CashShopCoinType.WCoinC, 300).ConfigureAwait(false);
        await button.TradeButtonChangedAsync(receiver, TradeButtonState.Checked).ConfigureAwait(false);

        await coins.OfferCoinsAsync(giver, CashShopCoinType.WCoinC, 1).ConfigureAwait(false);
        Assert.That(receiver.PlayerState.CurrentState, Is.EqualTo(PlayerState.TradeOpened));

        await button.TradeButtonChangedAsync(giver, TradeButtonState.Checked).ConfigureAwait(false);
        await coins.OfferCoinsAsync(giver, CashShopCoinType.WCoinC, 0).ConfigureAwait(false);
        Assert.That(giver.TradingCoins, Is.EqualTo(new TradeCoinOffer(CashShopCoinType.WCoinC, 1)));
    }

    /// <summary>
    /// Tests that the whole trade is cancelled, when the coins aren't available anymore at its end.
    /// </summary>
    [Test]
    public async ValueTask TradeIsCancelledWhenCoinsAreMissingAtTheEndAsync()
    {
        var (giver, receiver) = await OpenTradeAsync().ConfigureAwait(false);
        await new TradeCoinsAction().OfferCoinsAsync(giver, CashShopCoinType.WCoinC, 300).ConfigureAwait(false);
        await new TradeMoneyAction().TradeMoneyAsync(receiver, 1_000).ConfigureAwait(false);
        giver.Account!.WCoinC = 299;

        await FinishAsync(giver, receiver).ConfigureAwait(false);

        AssertTradeEnded(giver, receiver);
        Assert.That(giver.Account.WCoinC, Is.EqualTo(299));
        Assert.That(receiver.Account!.WCoinC, Is.EqualTo(StartBalance));
        Assert.That(giver.Money, Is.EqualTo(receiver.Money));
    }

    /// <summary>
    /// Tests that the coins go back, when the items don't fit into the inventory at the end.
    /// </summary>
    [Test]
    public async ValueTask CoinsGoBackWhenTheInventoryIsFullAsync()
    {
        var definition = new Persistence.BasicModel.ItemDefinition { Number = 1, Group = 14, Width = 1, Height = 1, Durability = 1, IsTradable = true };
        Item CreateItem() => new Persistence.BasicModel.Item { Definition = definition, Durability = 1 };
        var (giver, receiver) = await CreatePlayersAsync().ConfigureAwait(false);
        await giver.Inventory!.AddItemAsync(20, CreateItem()).ConfigureAwait(false);
        while (await receiver.Inventory!.AddItemAsync(CreateItem()).ConfigureAwait(false))
        {
            // until it's full
        }

        await RequestTradeAsync(giver, receiver).ConfigureAwait(false);
        await new MoveItemAction().MoveItemAsync(giver, 20, Storages.Inventory, 0, Storages.Trade).ConfigureAwait(false);
        Assert.That(giver.TemporaryStorage!.Items, Is.Not.Empty);
        await new TradeCoinsAction().OfferCoinsAsync(giver, CashShopCoinType.WCoinC, 300).ConfigureAwait(false);
        await new TradeCoinsAction().OfferCoinsAsync(receiver, CashShopCoinType.WCoinC, 200).ConfigureAwait(false);

        await FinishAsync(giver, receiver).ConfigureAwait(false);

        AssertTradeEnded(giver, receiver);
        AssertBalancesUnchanged(giver, receiver);
        Assert.That(giver.Inventory.GetItem(20), Is.Not.Null);
    }

    private static void AssertTradeEnded(params Player[] players)
    {
        foreach (var player in players)
        {
            Assert.That(player.PlayerState.CurrentState, Is.EqualTo(PlayerState.EnteredWorld));
            Assert.That(player.TradingCoins, Is.Null);
        }
    }

    private static void AssertBalancesUnchanged(params Player[] players)
        => Assert.That(players.Select(player => player.Account!.WCoinC), Is.All.EqualTo(StartBalance));

    private static async ValueTask FinishAsync(Player trader, Player partner)
    {
        var action = new TradeButtonAction();
        await action.TradeButtonChangedAsync(trader, TradeButtonState.Checked).ConfigureAwait(false);
        await action.TradeButtonChangedAsync(partner, TradeButtonState.Checked).ConfigureAwait(false);
    }

    private static async ValueTask RequestTradeAsync(Player requester, Player accepter)
    {
        await new TradeRequestAction().RequestTradeAsync(requester, accepter).ConfigureAwait(false);
        await new TradeAcceptAction().HandleTradeAcceptAsync(accepter, true).ConfigureAwait(false);
        Assert.That(requester.PlayerState.CurrentState, Is.EqualTo(PlayerState.TradeOpened));
    }

    private static async ValueTask<(Player Giver, Player Receiver)> OpenTradeAsync()
    {
        var (giver, receiver) = await CreatePlayersAsync().ConfigureAwait(false);
        await RequestTradeAsync(giver, receiver).ConfigureAwait(false);
        return (giver, receiver);
    }

    private static async ValueTask<(Player Giver, Player Receiver)> CreatePlayersAsync()
    {
        var gameContext = GameContextTestHelper.CreateGameContext(
        [
            new PlugInConfiguration { TypeId = typeof(PlayerShopCurrenciesFeaturePlugIn).GUID, IsActive = false },
        ]);
        var configuration = new PlayerShopCurrenciesConfiguration { IsWCoinCAllowed = true, IsGoblinPointsAllowed = true };
        gameContext.FeaturePlugIns.AddPlugIn(new PlayerShopCurrenciesFeaturePlugIn { Configuration = configuration }, true);
        var giver = await PlayerTestHelper.CreatePlayerAsync(gameContext).ConfigureAwait(false);
        var receiver = await PlayerTestHelper.CreatePlayerAsync(gameContext).ConfigureAwait(false);
        foreach (var player in new[] { giver, receiver })
        {
            player.Money = 1_000_000;
            player.Account!.WCoinC = player.Account.WCoinP = player.Account.GoblinPoints = StartBalance;
        }

        return (giver, receiver);
    }
}
