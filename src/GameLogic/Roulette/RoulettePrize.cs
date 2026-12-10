// <copyright file="RoulettePrize.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.Roulette;

/// <summary>
/// A prize of the roulette.
/// </summary>
public class RoulettePrize
{
    /// <summary>
    /// Gets or sets the group of the item.
    /// </summary>
    public byte ItemGroup { get; set; }

    /// <summary>
    /// Gets or sets the number of the item.
    /// </summary>
    public short ItemNumber { get; set; }

    /// <summary>
    /// Gets or sets the level of the item.
    /// </summary>
    public byte ItemLevel { get; set; }

    /// <summary>
    /// Gets or sets the weight of the prize: its chance is its weight divided by the sum of the weights of all prizes.
    /// </summary>
    public int Weight { get; set; } = 1;

    /// <summary>
    /// Gets or sets the number of items of the prize; a stackable item is given as one stack.
    /// </summary>
    public byte Count { get; set; } = 1;

    /// <summary>
    /// Gets or sets the rarity of the prize, which gives it its colour in the client and decides whether it is announced.
    /// </summary>
    public RouletteRarity Rarity { get; set; }

    /// <inheritdoc />
    public override string ToString()
    {
        return $"{this.ItemGroup}/{this.ItemNumber} +{this.ItemLevel} x{this.Count} ({this.Rarity}, {this.Weight})";
    }
}
