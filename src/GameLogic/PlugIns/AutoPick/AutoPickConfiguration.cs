// <copyright file="AutoPickConfiguration.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlugIns.AutoPick;

/// <summary>
/// The configuration of the automatic pick up of /pick.
/// </summary>
public class AutoPickConfiguration
{
    /// <summary>
    /// Gets or sets the categories which a player can pick up, e.g. "bless".
    /// </summary>
    [Display(ResourceType = typeof(PlugInResources), Name = nameof(PlugInResources.AutoPickConfiguration_Categories_Name))]
    public IList<AutoPickCategory> Categories { get; set; } = CreateDefaultCategories();

    /// <summary>
    /// Gets or sets the distance in tiles up to which drops are picked up.
    /// </summary>
    [Display(ResourceType = typeof(PlugInResources), Name = nameof(PlugInResources.AutoPickConfiguration_Range_Name))]
    public byte Range { get; set; } = 8;

    /// <summary>
    /// Gets or sets the maximum number of drops which are picked up per second.
    /// </summary>
    [Display(ResourceType = typeof(PlugInResources), Name = nameof(PlugInResources.AutoPickConfiguration_MaximumPerSecond_Name))]
    public byte MaximumPerSecond { get; set; } = 3;

    /// <summary>
    /// Gets or sets the numbers of the maps without automatic pick up, e.g. of events.
    /// </summary>
    [Display(ResourceType = typeof(PlugInResources), Name = nameof(PlugInResources.AutoPickConfiguration_DisabledMaps_Name))]
    public IList<short> DisabledMaps { get; set; } = new List<short>();

    /// <summary>
    /// Creates the categories of the former server: bless, soul, chaos, life, zen, and excellent items.
    /// </summary>
    /// <returns>The default categories.</returns>
    public static IList<AutoPickCategory> CreateDefaultCategories() =>
    [
        new() { Name = "bless", ItemGroup = 14, ItemNumber = 13 },
        new() { Name = "soul", ItemGroup = 14, ItemNumber = 14 },
        new() { Name = "chaos", ItemGroup = 12, ItemNumber = 15 },
        new() { Name = "life", ItemGroup = 14, ItemNumber = 16 },
        new() { Name = "creation", ItemGroup = 14, ItemNumber = 22 },
        new() { Name = "zen", Kind = AutoPickKind.Money },
        new() { Name = "exc", Kind = AutoPickKind.Excellent },
        new() { Name = "ancient", Kind = AutoPickKind.Ancient },
    ];
}
