// <copyright file="OfflineLevelingConfiguration.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlugIns.ChatCommands;

/// <summary>
/// The configuration of the <see cref="OfflineLevelingChatCommandPlugIn"/>.
/// </summary>
public class OfflineLevelingConfiguration
{
    /// <summary>
    /// Gets or sets the hours after which an offline leveling session ends; 0 is no limit.
    /// </summary>
    [Display(ResourceType = typeof(PlugInResources), Name = nameof(PlugInResources.OfflineStoreConfiguration_Hours_Name))]
    public int Hours { get; set; } = 4;

    /// <summary>
    /// Gets or sets the hours after which an offline leveling session of a VIP account ends; 0 is no limit.
    /// </summary>
    [Display(ResourceType = typeof(PlugInResources), Name = nameof(PlugInResources.OfflineStoreConfiguration_VipHours_Name))]
    public int VipHours { get; set; } = 12;
}
