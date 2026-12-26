// <copyright file="CastleHuntFeeItem.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.CastleSiege.HuntFee;

/// <summary>
/// An item which is asked for as part of the entry fee of the Land of Trials.
/// </summary>
/// <param name="ItemGroup">The group of the item.</param>
/// <param name="ItemNumber">The number of the item.</param>
/// <param name="ItemLevel">The level of the item.</param>
/// <param name="Quantity">The number of items.</param>
public readonly record struct CastleHuntFeeItem(byte ItemGroup, short ItemNumber, byte ItemLevel, byte Quantity)
{
    /// <summary>
    /// Determines whether the item is of the kind of this fee item.
    /// </summary>
    /// <param name="item">The item.</param>
    /// <returns><see langword="true"/>, if the item has the group, number and level of this fee item.</returns>
    public bool Matches(Item item)
        => item.Definition is { } definition
           && definition.Group == this.ItemGroup
           && definition.Number == this.ItemNumber
           && item.Level == this.ItemLevel;
}
