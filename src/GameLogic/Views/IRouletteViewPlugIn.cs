// <copyright file="IRouletteViewPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.Views;

using MUnique.OpenMU.GameLogic.Roulette;

/// <summary>
/// The view of the roulette, for a client which has a window for it.
/// </summary>
public interface IRouletteViewPlugIn : IViewPlugIn
{
    /// <summary>
    /// Shows the roulette with its prizes, the price of a spin and the balance of the player.
    /// </summary>
    /// <param name="configuration">The configuration of the roulette.</param>
    /// <param name="balance">The amount of the currency the player has.</param>
    ValueTask ShowRouletteAsync(RouletteConfiguration configuration, int balance);

    /// <summary>
    /// Shows the result of a spin.
    /// </summary>
    /// <param name="result">The result.</param>
    /// <param name="prizeIndex">The index of the won prize in the configuration; 0 if nothing was won.</param>
    /// <param name="balance">The amount of the currency the player has after the spin.</param>
    ValueTask ShowSpinResultAsync(RouletteSpinResult result, int prizeIndex, int balance);

    /// <summary>
    /// Shows the result of several spins at once.
    /// </summary>
    /// <param name="result">The result.</param>
    /// <param name="prizeIndexes">The indexes of the won prizes in the configuration, one per spin; empty if nothing was won.</param>
    /// <param name="balance">The amount of the currency the player has after the spins.</param>
    ValueTask ShowMultiSpinResultAsync(RouletteSpinResult result, IReadOnlyList<int> prizeIndexes, int balance);
}
