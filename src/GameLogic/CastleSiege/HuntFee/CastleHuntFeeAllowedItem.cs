// <copyright file="CastleHuntFeeAllowedItem.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.CastleSiege.HuntFee;

/// <summary>
/// An item which the castle owner may ask for as part of the entry fee of the Land of Trials.
/// </summary>
public class CastleHuntFeeAllowedItem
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
    /// Gets or sets the highest number of these items which the castle owner may ask for.
    /// </summary>
    public byte MaximumQuantity { get; set; } = 10;

    /// <inheritdoc />
    public override string ToString() => $"{this.ItemGroup}/{this.ItemNumber} +{this.ItemLevel} (max. {this.MaximumQuantity})";
}
