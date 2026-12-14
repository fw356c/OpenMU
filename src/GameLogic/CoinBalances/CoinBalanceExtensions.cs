// <copyright file="CoinBalanceExtensions.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.CoinBalances;

using MUnique.OpenMU.GameLogic.Views.CashShop;

/// <summary>
/// Extensions to show the coins of the account (WCoin C, WCoin P and goblin points) to the player.
/// </summary>
public static class CoinBalanceExtensions
{
    /// <summary>
    /// Sends the coins of the account to the client, which shows them e.g. in its inventory window.
    /// </summary>
    /// <param name="player">The player.</param>
    public static async ValueTask ShowCoinBalancesAsync(this Player player)
    {
        if (player.Account is { } account)
        {
            await player.InvokeViewPlugInAsync<ICashShopViewPlugIn>(p => p.ShowPointsAsync(account)).ConfigureAwait(false);
        }
    }
}
