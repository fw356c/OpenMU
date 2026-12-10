// <copyright file="RouletteSpinResult.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.Roulette;

/// <summary>
/// The result of a spin of the roulette.
/// </summary>
/// <remarks>The values are sent to the client; don't change them.</remarks>
public enum RouletteSpinResult
{
    /// <summary>
    /// A prize was won.
    /// </summary>
    Won = 0,

    /// <summary>
    /// The player doesn't have enough of the currency.
    /// </summary>
    NotEnoughCurrency = 1,

    /// <summary>
    /// The inventory has no space for the prize.
    /// </summary>
    InventoryFull = 2,

    /// <summary>
    /// The roulette is disabled, or can't be used now.
    /// </summary>
    Disabled = 3,
}
