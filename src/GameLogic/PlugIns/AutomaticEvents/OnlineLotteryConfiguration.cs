// <copyright file="OnlineLotteryConfiguration.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlugIns.AutomaticEvents;

using MUnique.OpenMU.GameLogic.PlugIns.PeriodicTasks;
using MUnique.OpenMU.GameLogic.Rewards;

/// <summary>
/// The configuration of the <see cref="OnlineLotteryPlugIn"/>.
/// </summary>
public class OnlineLotteryConfiguration : PeriodicTaskConfiguration
{
    /// <summary>
    /// Gets or sets the number of the map whose players take part; empty for all players.
    /// </summary>
    [Display(ResourceType = typeof(PlugInResources), Name = nameof(PlugInResources.OnlineLotteryConfiguration_MapNumber_Name))]
    public short? MapNumber { get; set; }

    /// <summary>
    /// Gets or sets the rewards of the winner; one of them is drawn by their weights.
    /// </summary>
    [Display(ResourceType = typeof(PlugInResources), Name = nameof(PlugInResources.OnlineLotteryConfiguration_Rewards_Name))]
    public IList<RewardItem> Rewards { get; set; } = new List<RewardItem>();

    /// <summary>
    /// Creates the default configuration of the former server: announced five minutes before, the lottery draws a
    /// winner among all online players at 36 minutes past each hour.
    /// </summary>
    /// <returns>The default configuration.</returns>
    public static OnlineLotteryConfiguration CreateDefault() => new()
    {
        Timetable = Enumerable.Range(0, 24).Select(hour => new TimeOnly(hour, 31)).ToList(),
        PreStartMessageDelay = TimeSpan.FromMinutes(5),
        TaskDuration = TimeSpan.FromSeconds(5),
        Rewards =
        [
            new() { ItemGroup = 14, ItemNumber = 13, Weight = 3 },
            new() { ItemGroup = 14, ItemNumber = 14, Weight = 3 },
            new() { ItemGroup = 14, ItemNumber = 16, Weight = 2 },
            new() { ItemGroup = 14, ItemNumber = 11, Level = 9, Weight = 1 },
        ],
    };
}
