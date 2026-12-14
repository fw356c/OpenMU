// <copyright file="ShowCoinBalancesAfterEnterWorldPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.CoinBalances;

using System.Runtime.InteropServices;
using MUnique.OpenMU.GameLogic.PlugIns;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// Sends the coins of the account (WCoin C, WCoin P and goblin points) when the player enters the game, so that
/// the client can show them, e.g. in its inventory window, also when the cash shop is inactive.
/// </summary>
[PlugIn]
[Display(Name = nameof(PlugInResources.ShowCoinBalancesAfterEnterWorldPlugIn_Name), Description = nameof(PlugInResources.ShowCoinBalancesAfterEnterWorldPlugIn_Description), ResourceType = typeof(PlugInResources))]
[Guid("7B3E9D21-4F68-4C05-A1B7-2E8D6F3C9A54")]
public class ShowCoinBalancesAfterEnterWorldPlugIn : IPlayerStateChangedPlugIn
{
    /// <inheritdoc />
    public async ValueTask PlayerStateChangedAsync(Player player, State previousState, State currentState)
    {
        if (previousState != PlayerState.CharacterSelection || currentState != PlayerState.EnteredWorld)
        {
            return;
        }

        await player.ShowCoinBalancesAsync().ConfigureAwait(false);
    }
}
