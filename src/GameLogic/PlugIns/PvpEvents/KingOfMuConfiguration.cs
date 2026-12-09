// <copyright file="KingOfMuConfiguration.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlugIns.PvpEvents;

using MUnique.OpenMU.GameLogic.PlugIns.PeriodicTasks;
using MUnique.OpenMU.GameLogic.Rewards;

/// <summary>
/// The configuration of the <see cref="KingOfMuPlugIn"/>.
/// </summary>
public class KingOfMuConfiguration : PeriodicTaskConfiguration
{
    /// <summary>
    /// Gets or sets the number of the map of the throne.
    /// </summary>
    [Display(ResourceType = typeof(PlugInResources), Name = nameof(PlugInResources.KingOfMuConfiguration_MapNumber_Name))]
    public short MapNumber { get; set; } = 2;

    /// <summary>
    /// Gets or sets the x coordinate of the throne.
    /// </summary>
    [Display(ResourceType = typeof(PlugInResources), Name = nameof(PlugInResources.KingOfMuConfiguration_X_Name))]
    public byte X { get; set; } = 225;

    /// <summary>
    /// Gets or sets the y coordinate of the throne.
    /// </summary>
    [Display(ResourceType = typeof(PlugInResources), Name = nameof(PlugInResources.KingOfMuConfiguration_Y_Name))]
    public byte Y { get; set; } = 237;

    /// <summary>
    /// Gets or sets the distance from the throne up to which it can be taken.
    /// </summary>
    [Display(ResourceType = typeof(PlugInResources), Name = nameof(PlugInResources.KingOfMuConfiguration_Range_Name))]
    public byte Range { get; set; } = 1;

    /// <summary>
    /// Gets or sets the minimum number of members of a guild which takes the throne.
    /// </summary>
    [Display(ResourceType = typeof(PlugInResources), Name = nameof(PlugInResources.KingOfMuConfiguration_MinimumGuildMembers_Name))]
    public int MinimumGuildMembers { get; set; } = 1;

    /// <summary>
    /// Gets or sets the rewards of the online members of the winning guild.
    /// </summary>
    [Display(ResourceType = typeof(PlugInResources), Name = nameof(PlugInResources.KingOfMuConfiguration_GuildRewards_Name))]
    public IList<RewardItem> GuildRewards { get; set; } = new List<RewardItem>();

    /// <summary>
    /// Gets or sets the rewards of the three players who took the throne most often.
    /// </summary>
    [Display(ResourceType = typeof(PlugInResources), Name = nameof(PlugInResources.KingOfMuConfiguration_PlayerRewards_Name))]
    public IList<RewardItem> PlayerRewards { get; set; } = new List<RewardItem>();

    /// <summary>
    /// Creates the default configuration of the former server: the throne in Devias (225, 237), at 22:05, announced
    /// five minutes before, for 30 minutes.
    /// </summary>
    /// <returns>The default configuration.</returns>
    public static KingOfMuConfiguration CreateDefault() => new()
    {
        Timetable = [new TimeOnly(22, 0)],
        PreStartMessageDelay = TimeSpan.FromMinutes(5),
        TaskDuration = TimeSpan.FromMinutes(30),
        GuildRewards = [new() { ItemGroup = 14, ItemNumber = 13, Count = 1 }],
        PlayerRewards = [new() { ItemGroup = 14, ItemNumber = 11, Level = 12 }],
    };
}
