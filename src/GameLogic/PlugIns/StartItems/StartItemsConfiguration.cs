// <copyright file="StartItemsConfiguration.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlugIns.StartItems;

/// <summary>
/// The configuration of the <see cref="StartItemsPlugIn"/>.
/// </summary>
public class StartItemsConfiguration
{
    /// <summary>
    /// Gets or sets the start items.
    /// </summary>
    [Display(ResourceType = typeof(PlugInResources), Name = nameof(PlugInResources.StartItemsConfiguration_Items_Name))]
    public IList<StartItem> Items { get; set; } = new List<StartItem>();
}
