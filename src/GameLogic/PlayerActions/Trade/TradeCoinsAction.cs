// <copyright file="TradeCoinsAction.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlayerActions.Trade;

using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.GameLogic.CashShop;
using MUnique.OpenMU.GameLogic.PlayerShopCurrencies;
using MUnique.OpenMU.GameLogic.Views.Trade;

/// <summary>
/// Action to offer account coins, e.g. WCoin (C), in a trade.
/// </summary>
/// <remarks>
/// The same coins as in the personal stores are allowed, see <see cref="PlayerShopCurrenciesConfiguration"/>.
/// </remarks>
public class TradeCoinsAction
{
    /// <summary>
    /// Offers the specified amount of account coins. It replaces the previous offer of the player.
    /// </summary>
    /// <param name="player">The player.</param>
    /// <param name="coinType">The type of the coins.</param>
    /// <param name="amount">The amount of coins; 0, to take the offer back.</param>
    public async ValueTask OfferCoinsAsync(Player player, CashShopCoinType coinType, uint amount)
    {
        if (player.PlayerState.CurrentState != PlayerState.TradeOpened)
        {
            await player.ShowLocalizedBlueMessageAsync(nameof(PlayerMessage.UncheckTradeAcceptButtonFirst)).ConfigureAwait(false);
            await ShowOwnOfferAsync(player, coinType).ConfigureAwait(false);
            return;
        }

        if (amount > 0 && !await this.CheckOfferAsync(player, coinType, amount).ConfigureAwait(false))
        {
            await ShowOwnOfferAsync(player, coinType).ConfigureAwait(false);
            return;
        }

        var isOfferSet = false;
        await using (await player.PlayerState.TryBeginAdvanceToAsync(PlayerState.TradeOpened).ConfigureAwait(false))
        {
            // The state is locked here, so that the partner can't cancel or finish the trade in between.
            if (player.PlayerState.CurrentState == PlayerState.TradeOpened)
            {
                player.TradingCoins = amount > 0 ? new TradeCoinOffer(coinType, (int)amount) : null;
                isOfferSet = true;
            }
        }

        if (!isOfferSet)
        {
            return;
        }

        await ShowOwnOfferAsync(player, coinType).ConfigureAwait(false);
        await player.InvokeViewPlugInAsync<IChangeTradeButtonStatePlugIn>(p => p.ChangeTradeButtonStateAsync(TradeButtonState.Red)).ConfigureAwait(false);

        if (player.TradingPartner is { } tradingPartner)
        {
            // A changed offer takes both confirmations back, as a changed amount of money does.
            await tradingPartner.InvokeViewPlugInAsync<IShowTradeCoinsPlugIn>(p => p.ShowTradeCoinsAsync(false, coinType, (int)amount)).ConfigureAwait(false);
            await tradingPartner.PlayerState.TryAdvanceToAsync(PlayerState.TradeOpened).ConfigureAwait(false);
            await tradingPartner.InvokeViewPlugInAsync<IChangeTradeButtonStatePlugIn>(p => p.ChangeTradeButtonStateAsync(TradeButtonState.Red)).ConfigureAwait(false);
        }
    }

    private static ValueTask ShowOwnOfferAsync(Player player, CashShopCoinType requestedCoinType)
    {
        var (coinType, amount) = player.TradingCoins ?? new TradeCoinOffer(requestedCoinType, 0);
        return player.InvokeViewPlugInAsync<IShowTradeCoinsPlugIn>(p => p.ShowTradeCoinsAsync(true, coinType, amount));
    }

    private async ValueTask<bool> CheckOfferAsync(Player player, CashShopCoinType coinType, uint amount)
    {
        var currencyName = player.GetCurrencyName(new ShopPrice(1, CoinType: coinType));
        if (!ShopPrices.GetAllowedCoinTypes(player.GameContext).Contains(coinType)
            || player.TradingPartner is not Player tradingPartner
            || tradingPartner.ViewPlugIns.GetPlugIn<IShowTradeCoinsPlugIn>() is null)
        {
            // Coins which the client of the partner can't show would be given away unnoticed.
            await player.ShowLocalizedBlueMessageAsync(nameof(PlayerMessage.TradeCoinsNotAllowed), currencyName).ConfigureAwait(false);
            return false;
        }

        var maximumAmount = ShopPrices.GetMaximumAmount(player.GameContext, ShopPriceKind.AccountCoin);
        if (amount > maximumAmount)
        {
            await player.ShowLocalizedBlueMessageAsync(nameof(PlayerMessage.TradeCoinsTooMany), maximumAmount, currencyName).ConfigureAwait(false);
            return false;
        }

        await player.ApplyPendingCashShopCoinGrantsAsync().ConfigureAwait(false);
        if (player.Account is not { } account || account.GetCashShopCoins(coinType) < amount)
        {
            await player.ShowLocalizedBlueMessageAsync(nameof(PlayerMessage.TradeCoinsNotEnough), currencyName).ConfigureAwait(false);
            return false;
        }

        return true;
    }
}
