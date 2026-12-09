// <copyright file="JewelBankJewel.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.JewelBank;

/// <summary>
/// A jewel which can be kept in the jewel bank, together with its pack.
/// </summary>
public class JewelBankJewel
{
    /// <summary>
    /// Gets or sets the id of the jewel, which the client sends to deposit or withdraw it.
    /// </summary>
    public byte Id { get; set; }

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

    /// <summary>
    /// Gets or sets the id of the attribute of the account which holds the balance of the jewel.
    /// </summary>
    public Guid BalanceAttributeId { get; set; }
}
