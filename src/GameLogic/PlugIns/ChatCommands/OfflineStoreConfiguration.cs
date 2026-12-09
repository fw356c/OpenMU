// <copyright file="OfflineStoreConfiguration.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlugIns.ChatCommands;

/// <summary>
/// The configuration of the <see cref="OfflineStoreChatCommandPlugIn"/>.
/// </summary>
public class OfflineStoreConfiguration
{
    /// <summary>
    /// Gets or sets the duration in hours after which an offline store closes.
    /// </summary>
    [Display(ResourceType = typeof(PlugInResources), Name = nameof(PlugInResources.OfflineStoreConfiguration_Hours_Name))]
    public int Hours { get; set; } = 6;

    /// <summary>
    /// Gets or sets the duration in hours after which an offline store of a VIP account closes.
    /// </summary>
    [Display(ResourceType = typeof(PlugInResources), Name = nameof(PlugInResources.OfflineStoreConfiguration_VipHours_Name))]
    public int VipHours { get; set; } = 24;
}
