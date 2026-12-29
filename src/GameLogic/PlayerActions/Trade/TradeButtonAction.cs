// <copyright file="TradeButtonAction.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlayerActions.Trade;

using MUnique.OpenMU.GameLogic.PlugIns;
using MUnique.OpenMU.GameLogic.Views.Trade;
using MUnique.OpenMU.Persistence;
using Nito.AsyncEx;

/// <summary>
/// Action to change the trade button state.
/// </summary>
public class TradeButtonAction : BaseTradeAction
{
    /// <summary>
    /// Serializes finishing the trades. It requires the locks of the states of both traders, and two
    /// traders who confirm at the same time would otherwise wait for each other forever.
    /// </summary>
    private static readonly AsyncLock FinishTradeLock = new();

    /// <summary>
    /// Tries to change the trade button change to the new <paramref name="tradeButtonState"/>.
    /// </summary>
    /// <param name="trader">The trader.</param>
    /// <param name="tradeButtonState">The new state of the trade button.</param>
    public async ValueTask TradeButtonChangedAsync(ITrader trader, TradeButtonState tradeButtonState)
    {
        using var loggerScope = (trader as Player)?.Logger.BeginScope(this.GetType());
        var success = (tradeButtonState == TradeButtonState.Checked && await trader.PlayerState.TryAdvanceToAsync(PlayerState.TradeButtonPressed).ConfigureAwait(false))
                      || (tradeButtonState == TradeButtonState.Unchecked && await trader.PlayerState.TryAdvanceToAsync(PlayerState.TradeOpened).ConfigureAwait(false));
        if (!success)
        {
            return;
        }

        var tradingPartner = trader.TradingPartner;

        if (trader.PlayerState.CurrentState == PlayerState.TradeButtonPressed
            && tradingPartner is not null
            && tradingPartner.PlayerState.CurrentState == PlayerState.TradeButtonPressed)
        {
            TradeResult result;
            IReadOnlyList<TradeCoinTransfer> coinTransfers;

            // Both traders may have pressed the button at the same time, so that both get here.
            using (await FinishTradeLock.LockAsync().ConfigureAwait(false))
            {
                if (trader.TradingPartner != tradingPartner
                    || trader.PlayerState.CurrentState != PlayerState.TradeButtonPressed
                    || tradingPartner.PlayerState.CurrentState != PlayerState.TradeButtonPressed)
                {
                    // The trade already ended in the meantime, or one of the traders took its confirmation back.
                    return;
                }

                coinTransfers = TradeCoinTransfer.Create(trader, tradingPartner);
                result = await this.InternalFinishTradeAsync(trader, tradingPartner, coinTransfers).ConfigureAwait(false);
                if (result != TradeResult.Success)
                {
                    await this.CancelTradeAsync(tradingPartner).ConfigureAwait(false);
                    await this.CancelTradeAsync(trader).ConfigureAwait(false);
                    (trader as Player)?.Logger.LogDebug($"Cancelled the trade because of unfinished state. trader: {trader.Name}, partner:{tradingPartner.Name}");
                }
            }

            if (result == TradeResult.Success)
            {
                // The items are already saved, but the zen is part of the characters, and the coins of the accounts.
                // It's done without the lock: saving waits for the running packet handler of the partner, which may
                // wait for the lock, when it pressed the button at the same time.
                // Who gave coins is saved first, so that a crash in between can't duplicate them.
                foreach (var savedTrader in coinTransfers.Select(transfer => transfer.Giver).Concat([trader, tradingPartner]).Distinct())
                {
                    await this.SaveAfterTradeAsync(savedTrader).ConfigureAwait(false);
                }

                foreach (var coinTransfer in coinTransfers)
                {
                    await coinTransfer.NotifyAsync().ConfigureAwait(false);
                }
            }

            await trader.InvokeViewPlugInAsync<ITradeFinishedPlugIn>(p => p.TradeFinishedAsync(result)).ConfigureAwait(false);
            await tradingPartner.InvokeViewPlugInAsync<ITradeFinishedPlugIn>(p => p.TradeFinishedAsync(result)).ConfigureAwait(false);
        }
        else if (tradingPartner is not null)
        {
            await tradingPartner.InvokeViewPlugInAsync<IChangeTradeButtonStatePlugIn>(p => p.ChangeTradeButtonStateAsync(TradeButtonState.Checked)).ConfigureAwait(false);
        }
        else
        {
            // nothing to do.
        }
    }

    private static async ValueTask<bool> TryAddItemsOfTradingPartnerAsync(ITrader trader)
    {
        if (trader.TradingPartner?.TemporaryStorage?.Items.Any() ?? false)
        {
            return await trader.Inventory!.TryTakeAllAsync(trader.TradingPartner.TemporaryStorage!).ConfigureAwait(false);
        }

        return true;
    }

    private static bool ExceedsMoneyLimit(ITrader receiver, int receivedMoney)
    {
        // Calculated as long, because the sum may not fit into an int, and would wrap to a negative value.
        var maximum = receiver.GameContext?.Configuration?.MaximumInventoryMoney ?? int.MaxValue;
        return receivedMoney > 0 && (long)receiver.Money + receivedMoney > maximum;
    }

    private static async ValueTask SendMoneyLimitMessagesAsync(ITrader receiver, ITrader giver)
    {
        if (!ExceedsMoneyLimit(receiver, giver.TradingMoney))
        {
            return;
        }

        if (receiver is Player receivingPlayer)
        {
            await receivingPlayer.ShowLocalizedBlueMessageAsync(nameof(PlayerMessage.TradeZenLimitReached)).ConfigureAwait(false);
        }

        if (giver is Player givingPlayer)
        {
            await givingPlayer.ShowLocalizedBlueMessageAsync(nameof(PlayerMessage.TradeZenLimitReachedByPartner), receiver.Name).ConfigureAwait(false);
        }
    }

    private static async ValueTask TakeBackAsync(IEnumerable<Item> items, ITrader receiver, ITrader owner, IReadOnlyDictionary<Item, byte> offeredSlots)
    {
        foreach (var item in items)
        {
            if (receiver.Inventory!.Items?.Contains(item) is not true)
            {
                continue;
            }

            await receiver.Inventory.RemoveItemAsync(item).ConfigureAwait(false);
            await owner.TemporaryStorage!.AddItemAsync(offeredSlots[item], item).ConfigureAwait(false);
        }
    }

    private async ValueTask<TradeResult> InternalFinishTradeAsync(ITrader trader, ITrader tradingPartner, IReadOnlyList<TradeCoinTransfer> coinTransfers)
    {
        await using var context = await trader.PlayerState.TryBeginAdvanceToAsync(PlayerState.EnteredWorld).ConfigureAwait(false);
        await using var partnerContext = await tradingPartner.PlayerState.TryBeginAdvanceToAsync(PlayerState.EnteredWorld).ConfigureAwait(false);
        if (!context.Allowed || !partnerContext.Allowed)
        {
            KeepTradeState();
            (trader as Player)?.Logger.LogDebug($"Unexpected player states. {trader.Name}:{trader.PlayerState}, {tradingPartner.Name}:{tradingPartner.PlayerState}");
            return TradeResult.Cancelled;
        }

        // Checked before anything is moved, so that the cancellation gives everything back. It's checked here,
        // and not only when the money is put into the trade, because the receiver may gain money in between.
        if (ExceedsMoneyLimit(trader, tradingPartner.TradingMoney) || ExceedsMoneyLimit(tradingPartner, trader.TradingMoney))
        {
            await SendMoneyLimitMessagesAsync(trader, tradingPartner).ConfigureAwait(false);
            await SendMoneyLimitMessagesAsync(tradingPartner, trader).ConfigureAwait(false);
            KeepTradeState();
            return TradeResult.Cancelled;
        }

        using var itemContext = trader.GameContext.PersistenceContextProvider.CreateNewTradeContext();
        var traderItems = trader.TemporaryStorage!.Items.ToList();
        var tradePartnerItems = tradingPartner.TemporaryStorage!.Items.ToList();
        var offeredSlots = traderItems.Concat(tradePartnerItems).ToDictionary<Item, Item, byte>(item => item, item => item.ItemSlot, ReferenceEqualityComparer.Instance);

        // Checked here, and not only when an item is moved into the trade: the temporary storage
        // is shared with other windows (e.g. the chaos machine), so it may already contain items.
        // Both are checked, so that each trader gets the message about their own items.
        var traderItemsAreTradable = await this.CheckItemsAreTradableAsync(trader, traderItems).ConfigureAwait(false);
        var partnerItemsAreTradable = await this.CheckItemsAreTradableAsync(tradingPartner, tradePartnerItems).ConfigureAwait(false);
        if (!traderItemsAreTradable || !partnerItemsAreTradable)
        {
            KeepTradeState();
            return TradeResult.Cancelled;
        }

        if (!TradeCoinTransfer.TryWithdraw(coinTransfers))
        {
            await this.SendMessageAsync(trader, nameof(PlayerMessage.TradeCoinsFailed)).ConfigureAwait(false);
            await this.SendMessageAsync(tradingPartner, nameof(PlayerMessage.TradeCoinsFailed)).ConfigureAwait(false);
            KeepTradeState();
            return TradeResult.Cancelled;
        }

        this.AttachItemsToPersistenceContext(traderItems, itemContext);
        this.AttachItemsToPersistenceContext(tradePartnerItems, itemContext);

        if (!await TryAddItemsOfTradingPartnerAsync(trader).ConfigureAwait(false) || !await TryAddItemsOfTradingPartnerAsync(tradingPartner).ConfigureAwait(false))
        {
            // TODO: Maybe notify which player has the full inventory.
            await this.SendMessageAsync(trader, nameof(PlayerMessage.InventoryFull)).ConfigureAwait(false);
            await this.SendMessageAsync(tradingPartner, nameof(PlayerMessage.InventoryFull)).ConfigureAwait(false);
            await TakeBackOffersAsync().ConfigureAwait(false);
            KeepTradeState();
            return TradeResult.FailedByFullInventory;
        }

        var itemsCommitted = false;
        try
        {
            this.DetachItemsFromPersistenceContext(traderItems, trader.PersistenceContext);
            this.DetachItemsFromPersistenceContext(tradePartnerItems, trader.TradingPartner!.PersistenceContext);
            if (!await itemContext.SaveChangesAsync().ConfigureAwait(false))
            {
                throw new InvalidOperationException("Trade item changes were not saved.");
            }

            itemsCommitted = true;

            // Item ownership is now committed. Move the escrowed money before any
            // post-commit attachment or client notification can fail.
            trader.Money += trader.TradingPartner.TradingMoney;
            trader.TradingPartner.Money += trader.TradingMoney;
            foreach (var coinTransfer in coinTransfers)
            {
                coinTransfer.Complete();
            }

            // Attaching a transferred item's entire graph would walk the receiving
            // inventory and can collide with items that context already tracks.
            this.AttachTransferredItemsToPersistenceContext(traderItems, trader.TradingPartner.PersistenceContext);
            this.AttachTransferredItemsToPersistenceContext(tradePartnerItems, trader.PersistenceContext);
            await trader.TradingPartner.InvokeViewPlugInAsync<IChangeTradeButtonStatePlugIn>(p => p.ChangeTradeButtonStateAsync(TradeButtonState.Checked)).ConfigureAwait(false);
            this.ResetTradeState(trader.TradingPartner);
            this.ResetTradeState(trader);
            this.CallPlugIn(traderItems, trader, tradingPartner);
            this.CallPlugIn(tradePartnerItems, tradingPartner, trader);
            FinishedTrades.Add(1);
            return TradeResult.Success;
        }
        catch (Exception exception)
        {
            if (itemsCommitted)
            {
                // SaveChanges already committed item ownership. Cancelling the trade
                // here would replay both inventory backups over the committed state.
                // A remaining attachment failure needs operator investigation, but it
                // must never turn a persisted trade into a reported cancellation.
                (trader as Player)?.Logger.LogCritical(
                    exception,
                    "Trade was committed but post-commit completion failed. trader: {Trader}, partner: {Partner}.",
                    trader.Name,
                    tradingPartner.Name);
                this.ResetTradeState(tradingPartner);
                this.ResetTradeState(trader);
                FinishedTrades.Add(1);
                return TradeResult.Success;
            }

            await this.SendMessageAsync(trader, nameof(PlayerMessage.UnexpectedErrorDuringClosingTrade)).ConfigureAwait(false);
            await this.SendMessageAsync(tradingPartner, nameof(PlayerMessage.UnexpectedErrorDuringClosingTrade)).ConfigureAwait(false);
            await TakeBackOffersAsync().ConfigureAwait(false);
            this.TryAttachAgain(traderItems, trader);
            this.TryAttachAgain(tradePartnerItems, tradingPartner);
            KeepTradeState();
            (trader as Player)?.Logger.LogError(exception, $"An unexpected error occured during closing the trade. trader: {trader.Name}, partner:{tradingPartner.Name}");
            return TradeResult.Cancelled;
        }

        // The traders stay in the state of the trade until it's cancelled by the caller,
        // so that no other action can change their inventories in between.
        void KeepTradeState()
        {
            context.Allowed = false;
            partnerContext.Allowed = false;
        }

        // The cancellation only gives back what a trader still has, so the offered items have to be back
        // in the trade window of their owner before. The coins go back to the account directly.
        async ValueTask TakeBackOffersAsync()
        {
            foreach (var coinTransfer in coinTransfers)
            {
                coinTransfer.GiveBack();
            }

            await TakeBackAsync(traderItems, tradingPartner, trader, offeredSlots).ConfigureAwait(false);
            await TakeBackAsync(tradePartnerItems, trader, tradingPartner, offeredSlots).ConfigureAwait(false);
        }
    }

    /// <summary>
    /// Attaches the items, which were detached for a trade which couldn't be saved, to the context of their owner again.
    /// Otherwise, later changes of them (e.g. selling or dropping them) wouldn't be saved.
    /// </summary>
    /// <param name="items">The items.</param>
    /// <param name="owner">The owner of the items.</param>
    private void TryAttachAgain(IEnumerable<Item> items, ITrader owner)
    {
        try
        {
            this.AttachTransferredItemsToPersistenceContext(items, owner.PersistenceContext);
        }
        catch (Exception ex)
        {
            owner.Logger.LogError(ex, "Couldn't attach the items of a failed trade of {owner} again.", owner.Name);
        }
    }

    private async ValueTask<bool> CheckItemsAreTradableAsync(ITrader trader, IEnumerable<Item> items)
    {
        var notTradable = items.FirstOrDefault(item => item.Definition is { IsTradable: false } || item.IsTimeLimited());
        if (notTradable is null)
        {
            return true;
        }

        (trader as Player)?.Logger.LogWarning(
            "Trader {0} offered {1}, which its item definition doesn't allow to trade. The trade is cancelled.",
            trader.Name,
            notTradable);
        await this.SendMessageAsync(trader, nameof(PlayerMessage.ItemCannotBeTraded)).ConfigureAwait(false);
        return false;
    }

    private async ValueTask SaveAfterTradeAsync(ITrader trader)
    {
        try
        {
            await trader.SaveProgressAsync().ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            trader.Logger.LogError(ex, "Couldn't save the progress of {trader} after a trade.", trader.Name);
        }
    }

    private void CallPlugIn(IEnumerable<Item> items, ITrader source, ITrader target)
    {
        var point = target.GameContext.PlugInManager.GetPlugInPoint<IItemTradedToOtherPlayerPlugIn>();
        if (point is null)
        {
            return;
        }

        foreach (var item in items)
        {
            point.ItemTraded(source, target, item);
        }
    }

    private void AttachItemsToPersistenceContext(IEnumerable<Item> items, IContext itemContext)
    {
        foreach (var item in items)
        {
            itemContext.Attach(item);
        }
    }

    private void AttachTransferredItemsToPersistenceContext(IEnumerable<Item> items, IContext itemContext)
    {
        foreach (var item in items)
        {
            itemContext.AttachWithoutParent(item);
        }
    }

    private void DetachItemsFromPersistenceContext(IEnumerable<Item> items, IContext itemContext)
    {
        foreach (var item in items)
        {
            itemContext.Detach(item);
        }
    }
}