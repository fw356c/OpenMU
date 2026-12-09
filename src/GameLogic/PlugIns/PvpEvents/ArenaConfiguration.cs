// <copyright file="ArenaConfiguration.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlugIns.PvpEvents;

/// <summary>
/// The configuration of the <see cref="ArenaPlugIn"/> and the <see cref="ClassArenaPlugIn"/>.
/// </summary>
public class ArenaConfiguration : PvpEventConfiguration
{
    /// <summary>
    /// Gets or sets the number of the best players who win.
    /// </summary>
    [Display(ResourceType = typeof(PlugInResources), Name = nameof(PlugInResources.ArenaConfiguration_Winners_Name))]
    public int Winners { get; set; } = 3;

    /// <summary>
    /// Gets or sets the days of the week on which the arena takes place; empty for every day.
    /// </summary>
    [Display(ResourceType = typeof(PlugInResources), Name = nameof(PlugInResources.ArenaConfiguration_Days_Name))]
    public IList<DayOfWeek> Days { get; set; } = new List<DayOfWeek>();

    /// <summary>
    /// Gets or sets the classes of the rounds, by the order of the <see cref="PeriodicTasks.PeriodicTaskConfiguration.Timetable"/>:
    /// the first round is for the first class, and so on; each class by the number of its first generation, e.g. 0 for
    /// the dark wizards. Empty for all classes in every round.
    /// </summary>
    [Display(ResourceType = typeof(PlugInResources), Name = nameof(PlugInResources.ArenaConfiguration_RoundClasses_Name))]
    public IList<byte> RoundClasses { get; set; } = new List<byte>();

    /// <summary>
    /// Creates the default configuration of the survivor arena of the former server: every hour at ten past, all
    /// classes, 5 minutes; the three best players get a box of kundun +5.
    /// </summary>
    /// <returns>The default configuration.</returns>
    public static ArenaConfiguration CreateSurvivor() => new()
    {
        Timetable = Enumerable.Range(0, 24).Select(hour => new TimeOnly(hour, 5)).ToList(),
        PreStartMessageDelay = TimeSpan.FromMinutes(5),
        TaskDuration = TimeSpan.FromMinutes(5),
        Rewards = [new() { ItemGroup = 14, ItemNumber = 11, Level = 12 }],
    };

    /// <summary>
    /// Creates the default configuration of the class arenas of the former server: on saturdays at 17:00 (magic
    /// gladiators), 17:20 (dark wizards), 17:40 (dark knights), 18:00 (dark lords) and 18:20 (elves), 5 minutes each.
    /// </summary>
    /// <returns>The default configuration.</returns>
    public static ArenaConfiguration CreateClassArenas() => new()
    {
        Timetable = [new TimeOnly(16, 55), new TimeOnly(17, 15), new TimeOnly(17, 35), new TimeOnly(17, 55), new TimeOnly(18, 15)],
        PreStartMessageDelay = TimeSpan.FromMinutes(5),
        TaskDuration = TimeSpan.FromMinutes(5),
        Days = [DayOfWeek.Saturday],
        RoundClasses = [12, 0, 4, 16, 8],
        Rewards = [new() { ItemGroup = 14, ItemNumber = 11, Level = 12 }],
    };

    /// <inheritdoc />
    public override bool IsItTimeToStart(TimeZoneInfo serverTimeZone)
    {
        var today = TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, serverTimeZone).DayOfWeek;
        return (this.Days.Count == 0 || this.Days.Contains(today)) && base.IsItTimeToStart(serverTimeZone);
    }
}
