// <copyright file="TradeCoinTransfer.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlayerActions.Trade;

using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.GameLogic.CashShop;
using MUnique.OpenMU.GameLogic.CoinBalances;
using MUnique.OpenMU.GameLogic.PlayerShopCurrencies;

/// <summary>
/// The transfer of the account coins which one trader gives to the other one when a trade is finished.
/// </summary>
internal sealed class TradeCoinTransfer
{
    private readonly Player _giver;
    private readonly Player _receiver;
    private readonly TradeCoinOffer _offer;
    private bool _isWithdrawn;

    private TradeCoinTransfer(Player giver, Player receiver, TradeCoinOffer offer)
    {
        this._giver = giver;
        this._receiver = receiver;
        this._offer = offer;
    }

    /// <summary>
    /// Gets the player who gives the coins.
    /// </summary>
    public Player Giver => this._giver;

    /// <summary>
    /// Creates the transfers of the offers of both traders.
    /// </summary>
    /// <param name="trader">The trader.</param>
    /// <param name="tradingPartner">The trading partner.</param>
    /// <returns>The transfers; empty, if no coins are offered.</returns>
    public static IReadOnlyList<TradeCoinTransfer> Create(ITrader trader, ITrader tradingPartner)
    {
        if (trader is not Player player || tradingPartner is not Player partner)
        {
            return [];
        }

        var transfers = new List<TradeCoinTransfer>(2);
        if (player.TradingCoins is { } offer)
        {
            transfers.Add(new(player, partner, offer));
        }

        if (partner.TradingCoins is { } partnerOffer)
        {
            transfers.Add(new(partner, player, partnerOffer));
        }

        return transfers;
    }

    /// <summary>
    /// Takes the coins of all transfers out of the accounts of their givers.
    /// </summary>
    /// <param name="transfers">The transfers.</param>
    /// <returns>
    /// <c>true</c>, if the coins of all transfers were taken; <c>false</c>, if a transfer isn't possible (anymore), and nothing was taken.
    /// </returns>
    /// <remarks>
    /// The offers were checked when they were made, but the configuration and the balances may have changed since then.
    /// The coins are taken before the items are saved, so that nothing else can spend them in the meantime.
    /// </remarks>
    public static bool TryWithdraw(IReadOnlyList<TradeCoinTransfer> transfers)
    {
        if (!transfers.All(transfer => transfer.IsPossible()))
        {
            return false;
        }

        foreach (var transfer in transfers)
        {
            transfer._isWithdrawn = true;
            Add(transfer._giver, transfer._offer.CoinType, -transfer._offer.Amount);
        }

        return true;
    }

    /// <summary>
    /// Gives withdrawn coins back to their giver, because the trade failed.
    /// </summary>
    public void GiveBack() => this.Deposit(this._giver);

    /// <summary>
    /// Adds the withdrawn coins to the account of the receiver.
    /// </summary>
    public void Complete()
    {
        this.Deposit(this._receiver);
        this._giver.Logger.LogInformation("{giver} gave {amount} {coinType} to {receiver} in a trade.", this._giver, this._offer.Amount, this._offer.CoinType, this._receiver);
    }

    /// <summary>
    /// Informs both players about the transferred coins.
    /// </summary>
    public async ValueTask NotifyAsync()
    {
        var price = new ShopPrice(this._offer.Amount, CoinType: this._offer.CoinType);
        await this._giver.ShowLocalizedBlueMessageAsync(nameof(PlayerMessage.TradeCoinsGiven), price.Amount, this._giver.GetCurrencyName(price)).ConfigureAwait(false);
        await this._receiver.ShowLocalizedBlueMessageAsync(nameof(PlayerMessage.TradeCoinsReceived), price.Amount, this._receiver.GetCurrencyName(price)).ConfigureAwait(false);
        await this._giver.ShowCoinBalancesAsync().ConfigureAwait(false);
        await this._receiver.ShowCoinBalancesAsync().ConfigureAwait(false);
    }

    private static void Add(Player player, CashShopCoinType coinType, int amount)
    {
        if (player.Account is { } account)
        {
            account.SetCashShopCoins(coinType, (int)Math.Min((long)account.GetCashShopCoins(coinType) + amount, int.MaxValue));
        }
    }

    private bool IsPossible()
    {
        var (coinType, amount) = this._offer;
        return amount > 0
               && this._giver.Account is { } giverAccount
               && this._receiver.Account is { } receiverAccount
               && ShopPrices.GetAllowedCoinTypes(this._giver.GameContext).Contains(coinType)
               && giverAccount.GetCashShopCoins(coinType) >= amount
               && (long)receiverAccount.GetCashShopCoins(coinType) + amount <= int.MaxValue;
    }

    private void Deposit(Player player)
    {
        if (this._isWithdrawn)
        {
            this._isWithdrawn = false;
            Add(player, this._offer.CoinType, this._offer.Amount);
        }
    }
}
