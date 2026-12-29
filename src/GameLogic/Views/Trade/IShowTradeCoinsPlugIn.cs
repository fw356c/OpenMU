// <copyright file="IShowTradeCoinsPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.Views.Trade;

using MUnique.OpenMU.DataModel.Configuration;

/// <summary>
/// Interface of a view whose implementation informs about the account coins which are offered in the trade.
/// </summary>
public interface IShowTradeCoinsPlugIn : IViewPlugIn
{
    /// <summary>
    /// Shows the offered account coins.
    /// </summary>
    /// <param name="isOwnOffer">If set to <c>true</c>, it's the offer of the player itself; otherwise, of the trade partner.</param>
    /// <param name="coinType">The type of the coins.</param>
    /// <param name="amount">The amount of coins; 0, if none are offered.</param>
    ValueTask ShowTradeCoinsAsync(bool isOwnOffer, CashShopCoinType coinType, int amount);
}
