// <copyright file="AutoPickCategory.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlugIns.AutoPick;

/// <summary>
/// A category of the automatic pick up, e.g. "bless", which a player turns on with /pick bless.
/// </summary>
public class AutoPickCategory
{
    /// <summary>
    /// Gets or sets the name which the player types.
    /// </summary>
    [Display(ResourceType = typeof(PlugInResources), Name = nameof(PlugInResources.AutoPickCategory_Name_Name))]
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the kind of drops.
    /// </summary>
    [Display(ResourceType = typeof(PlugInResources), Name = nameof(PlugInResources.AutoPickCategory_Kind_Name))]
    public AutoPickKind Kind { get; set; }

    /// <summary>
    /// Gets or sets the group of the item, for <see cref="AutoPickKind.Item"/>.
    /// </summary>
    [Display(ResourceType = typeof(PlugInResources), Name = nameof(PlugInResources.AutoPickCategory_ItemGroup_Name))]
    public byte ItemGroup { get; set; }

    /// <summary>
    /// Gets or sets the number of the item, for <see cref="AutoPickKind.Item"/>.
    /// </summary>
    [Display(ResourceType = typeof(PlugInResources), Name = nameof(PlugInResources.AutoPickCategory_ItemNumber_Name))]
    public short ItemNumber { get; set; }
}
