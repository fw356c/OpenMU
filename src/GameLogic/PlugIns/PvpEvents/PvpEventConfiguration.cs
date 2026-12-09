// <copyright file="PvpEventConfiguration.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlugIns.PvpEvents;

using MUnique.OpenMU.GameLogic.PlugIns.PeriodicTasks;
using MUnique.OpenMU.GameLogic.Rewards;

/// <summary>
/// The configuration of a PvP event: where it takes place, who may take part, and the rewards.
/// The players register while the event is announced (<see cref="PeriodicTaskConfiguration.PreStartMessageDelay"/>),
/// and fight for <see cref="PeriodicTaskConfiguration.TaskDuration"/>.
/// </summary>
public class PvpEventConfiguration : PeriodicTaskConfiguration
{
    /// <summary>
    /// Gets or sets the number of the map; by default the arena.
    /// </summary>
    [Display(ResourceType = typeof(PlugInResources), Name = nameof(PlugInResources.PvpEventConfiguration_MapNumber_Name))]
    public short MapNumber { get; set; } = 6;

    /// <summary>
    /// Gets or sets the smallest x coordinate of the area of the event; by default the soccer ground of the arena.
    /// </summary>
    [Display(ResourceType = typeof(PlugInResources), Name = nameof(PlugInResources.PvpEventConfiguration_X1_Name))]
    public byte X1 { get; set; } = 55;

    /// <summary>
    /// Gets or sets the smallest y coordinate of the area of the event.
    /// </summary>
    [Display(ResourceType = typeof(PlugInResources), Name = nameof(PlugInResources.PvpEventConfiguration_Y1_Name))]
    public byte Y1 { get; set; } = 141;

    /// <summary>
    /// Gets or sets the largest x coordinate of the area of the event.
    /// </summary>
    [Display(ResourceType = typeof(PlugInResources), Name = nameof(PlugInResources.PvpEventConfiguration_X2_Name))]
    public byte X2 { get; set; } = 69;

    /// <summary>
    /// Gets or sets the largest y coordinate of the area of the event.
    /// </summary>
    [Display(ResourceType = typeof(PlugInResources), Name = nameof(PlugInResources.PvpEventConfiguration_Y2_Name))]
    public byte Y2 { get; set; } = 180;

    /// <summary>
    /// Gets or sets the minimum level of the participants.
    /// </summary>
    [Display(ResourceType = typeof(PlugInResources), Name = nameof(PlugInResources.PvpEventConfiguration_MinimumLevel_Name))]
    public int MinimumLevel { get; set; } = 1;

    /// <summary>
    /// Gets or sets the minimum number of participants; with less, the event is cancelled.
    /// </summary>
    [Display(ResourceType = typeof(PlugInResources), Name = nameof(PlugInResources.PvpEventConfiguration_MinimumParticipants_Name))]
    public int MinimumParticipants { get; set; } = 2;

    /// <summary>
    /// Gets or sets the rewards of each winner; one of them is drawn by their weights.
    /// </summary>
    [Display(ResourceType = typeof(PlugInResources), Name = nameof(PlugInResources.PvpEventConfiguration_Rewards_Name))]
    public IList<RewardItem> Rewards { get; set; } = new List<RewardItem>();
}
