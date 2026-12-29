// <copyright file="TradeCoinOffer.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic;

using MUnique.OpenMU.DataModel.Configuration;

/// <summary>
/// The account coins which a trader offers in a trade.
/// </summary>
/// <param name="CoinType">The type of the coins.</param>
/// <param name="Amount">The amount of coins.</param>
/// <remarks>
/// It's just an offer: the coins stay in the account until the trade is finished, so that a cancelled or
/// interrupted trade has nothing to give back.
/// </remarks>
public readonly record struct TradeCoinOffer(CashShopCoinType CoinType, int Amount);
