// <copyright file="JewelBankJewel.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.JewelBank;

/// <summary>
/// An item which can be kept in the item bank, e.g. a jewel together with its pack.
/// </summary>
public class JewelBankJewel
{
    /// <summary>
    /// Gets or sets the group of the item of the single jewel.
    /// </summary>
    public byte ItemGroup { get; set; }

    /// <summary>
    /// Gets or sets the number of the item of the single jewel.
    /// </summary>
    public short ItemNumber { get; set; }

    /// <summary>
    /// Gets or sets the level of the item, e.g. 12 for the box of kundun +5; 0 for the jewels.
    /// </summary>
    [Display(ResourceType = typeof(PlugInResources), Name = nameof(PlugInResources.JewelBankJewel_ItemLevel_Name))]
    public byte ItemLevel { get; set; }

    /// <summary>
    /// Gets or sets the group of the item of the pack, if the jewel has one.
    /// </summary>
    public byte? PackGroup { get; set; }

    /// <summary>
    /// Gets or sets the number of the item of the pack, if the jewel has one.
    /// </summary>
    public short? PackNumber { get; set; }

    /// <summary>
    /// Gets or sets the number of jewels of a pack of level 0. A pack of a higher level contains this number times its level plus one.
    /// </summary>
    public int JewelsPerPackLevel { get; set; } = 10;

    /// <inheritdoc />
    public override string ToString()
    {
        return $"{this.ItemGroup}/{this.ItemNumber} +{this.ItemLevel}";
    }
}
