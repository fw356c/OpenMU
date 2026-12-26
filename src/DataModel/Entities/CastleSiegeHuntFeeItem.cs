// <copyright file="CastleSiegeHuntFeeItem.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.DataModel.Entities;

/// <summary>
/// An item which the castle owner asks for as part of the entry fee of the Land of Trials.
/// </summary>
/// <remarks>
/// The kind of item is identified by its group, number and level, like the entries of the
/// configuration of the allowed fee items, so that the fee stays valid when the configuration changes.
/// </remarks>
public class CastleSiegeHuntFeeItem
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
    /// Gets or sets the number of items which are asked for.
    /// </summary>
    public byte Quantity { get; set; }

    /// <inheritdoc />
    public override string ToString()
    {
        return $"{this.ItemGroup}/{this.ItemNumber} +{this.ItemLevel}: {this.Quantity}";
    }
}
