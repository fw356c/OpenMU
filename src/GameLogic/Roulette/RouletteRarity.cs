// <copyright file="RouletteRarity.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.Roulette;

/// <summary>
/// The rarity of a prize of the roulette, which gives it its colour in the client and decides whether it is announced.
/// </summary>
/// <remarks>The values are sent to the client and kept in the configuration; don't change them.</remarks>
public enum RouletteRarity
{
    /// <summary>
    /// A common prize (grey).
    /// </summary>
    Common = 0,

    /// <summary>
    /// An uncommon prize (blue).
    /// </summary>
    Uncommon = 1,

    /// <summary>
    /// A rare prize (purple).
    /// </summary>
    Rare = 2,

    /// <summary>
    /// An epic prize (pink).
    /// </summary>
    Epic = 3,

    /// <summary>
    /// A legendary prize (gold).
    /// </summary>
    Legendary = 4,
}
