// <copyright file="TeamVsTeamConfiguration.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlugIns.PvpEvents;

/// <summary>
/// The configuration of the <see cref="TeamVsTeamPlugIn"/>.
/// </summary>
public class TeamVsTeamConfiguration : PvpEventConfiguration
{
    /// <summary>
    /// Creates the default configuration of the former server: at 13:50, 14:05 and 22:05 (each announced two minutes
    /// before), 10 minutes; the players of the winning team get a box of kundun +3 to +5.
    /// </summary>
    /// <returns>The default configuration.</returns>
    public static TeamVsTeamConfiguration CreateDefault() => new()
    {
        Timetable = [new TimeOnly(13, 48), new TimeOnly(14, 3), new TimeOnly(22, 3)],
        PreStartMessageDelay = TimeSpan.FromMinutes(2),
        TaskDuration = TimeSpan.FromMinutes(10),
        MinimumParticipants = 2,
        Rewards =
        [
            new() { ItemGroup = 14, ItemNumber = 11, Level = 10, Weight = 3 },
            new() { ItemGroup = 14, ItemNumber = 11, Level = 11, Weight = 2 },
            new() { ItemGroup = 14, ItemNumber = 11, Level = 12, Weight = 1 },
        ],
    };
}
