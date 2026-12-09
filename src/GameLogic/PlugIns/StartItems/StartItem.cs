// <copyright file="StartItem.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlugIns.StartItems;

/// <summary>
/// A start item of a character class.
/// </summary>
public class StartItem
{
    /// <summary>
    /// Gets or sets the number of the character class which gets the item, e.g. 0 for the dark wizard; empty for all classes.
    /// </summary>
    [Display(ResourceType = typeof(PlugInResources), Name = nameof(PlugInResources.StartItem_CharacterClassNumber_Name))]
    public byte? CharacterClassNumber { get; set; }

    /// <summary>
    /// Gets or sets the group of the item.
    /// </summary>
    [Display(ResourceType = typeof(PlugInResources), Name = nameof(PlugInResources.StartItem_ItemGroup_Name))]
    public byte ItemGroup { get; set; }

    /// <summary>
    /// Gets or sets the number of the item in its group.
    /// </summary>
    [Display(ResourceType = typeof(PlugInResources), Name = nameof(PlugInResources.StartItem_ItemNumber_Name))]
    public short ItemNumber { get; set; }

    /// <summary>
    /// Gets or sets the level of the item.
    /// </summary>
    [Display(ResourceType = typeof(PlugInResources), Name = nameof(PlugInResources.StartItem_Level_Name))]
    public byte Level { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the item has its skill.
    /// </summary>
    [Display(ResourceType = typeof(PlugInResources), Name = nameof(PlugInResources.StartItem_Skill_Name))]
    public bool Skill { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the item has luck.
    /// </summary>
    [Display(ResourceType = typeof(PlugInResources), Name = nameof(PlugInResources.StartItem_Luck_Name))]
    public bool Luck { get; set; }

    /// <summary>
    /// Gets or sets the level of the additional option (jewel of life), 0 for none.
    /// </summary>
    [Display(ResourceType = typeof(PlugInResources), Name = nameof(PlugInResources.StartItem_OptionLevel_Name))]
    public byte OptionLevel { get; set; }

    /// <summary>
    /// Gets or sets the excellent options as bits, as the client numbers them: bit 0 is the first excellent option.
    /// </summary>
    [Display(ResourceType = typeof(PlugInResources), Name = nameof(PlugInResources.StartItem_ExcellentOptions_Name))]
    public byte ExcellentOptions { get; set; }

    /// <summary>
    /// Gets or sets the number of days after which the item expires; 0 for an item which doesn't expire.
    /// </summary>
    [Display(ResourceType = typeof(PlugInResources), Name = nameof(PlugInResources.StartItem_DurationDays_Name))]
    public int DurationDays { get; set; }
}
