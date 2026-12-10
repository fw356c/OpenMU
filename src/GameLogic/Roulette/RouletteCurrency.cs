// <copyright file="RouletteCurrency.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.Roulette;

/// <summary>
/// What a spin of the roulette costs.
/// </summary>
/// <remarks>The values are sent to the client and kept in the configuration; don't change them.</remarks>
public enum RouletteCurrency
{
    /// <summary>
    /// An item of the inventory, e.g. the lucky coin.
    /// </summary>
    Item = 0,

    /// <summary>
    /// The zen of the character.
    /// </summary>
    Zen = 1,

    /// <summary>
    /// The WCoin (C) of the account.
    /// </summary>
    WCoinC = 2,

    /// <summary>
    /// The WCoin (P) of the account.
    /// </summary>
    WCoinP = 3,

    /// <summary>
    /// The goblin points of the account.
    /// </summary>
    GoblinPoints = 4,
}
