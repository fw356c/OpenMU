// <copyright file="ItemRainConfiguration.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlugIns.AutomaticEvents;

using MUnique.OpenMU.GameLogic.PlugIns.PeriodicTasks;

/// <summary>
/// The configuration of the <see cref="ItemRainPlugIn"/>.
/// </summary>
public class ItemRainConfiguration : PeriodicTaskConfiguration
{
    /// <summary>
    /// Gets or sets the number of the map.
    /// </summary>
    [Display(ResourceType = typeof(PlugInResources), Name = nameof(PlugInResources.ItemRainConfiguration_MapNumber_Name))]
    public short MapNumber { get; set; }

    /// <summary>
    /// Gets or sets the x coordinate of the center.
    /// </summary>
    [Display(ResourceType = typeof(PlugInResources), Name = nameof(PlugInResources.ItemRainConfiguration_X_Name))]
    public byte X { get; set; } = 145;

    /// <summary>
    /// Gets or sets the y coordinate of the center.
    /// </summary>
    [Display(ResourceType = typeof(PlugInResources), Name = nameof(PlugInResources.ItemRainConfiguration_Y_Name))]
    public byte Y { get; set; } = 135;

    /// <summary>
    /// Gets or sets the range around the center in which the items drop.
    /// </summary>
    [Display(ResourceType = typeof(PlugInResources), Name = nameof(PlugInResources.ItemRainConfiguration_Range_Name))]
    public byte Range { get; set; } = 5;

    /// <summary>
    /// Gets or sets the lots; <see cref="Rewards.RewardItem.Count"/> is the number of copies which drop.
    /// </summary>
    [Display(ResourceType = typeof(PlugInResources), Name = nameof(PlugInResources.ItemRainConfiguration_Lots_Name))]
    public IList<ItemRainLot> Lots { get; set; } = new List<ItemRainLot>();

    /// <summary>
    /// Creates the default configuration of the former server: at 9:00 and 21:00 in Lorencia (145, 135), announced five
    /// minutes before, jewels of chaos, bless, soul and life and boxes of kundun drop every 10 seconds.
    /// </summary>
    /// <returns>The default configuration.</returns>
    public static ItemRainConfiguration CreateDefault()
    {
        (byte Group, short Number, byte Level, byte Count)[] lots =
        [
            (12, 15, 0, 3), (12, 15, 0, 3), (14, 13, 0, 3), (14, 13, 0, 3), (14, 13, 0, 3), (14, 13, 0, 3),
            (14, 14, 0, 3), (14, 14, 0, 3), (14, 14, 0, 3), (14, 16, 0, 3), (14, 16, 0, 3), (14, 16, 0, 3),
            (14, 11, 8, 2), (14, 11, 9, 2), (14, 11, 10, 2), (14, 11, 10, 2), (14, 11, 11, 2), (14, 11, 12, 2),
        ];
        return new ItemRainConfiguration
        {
            Timetable = [new TimeOnly(8, 55), new TimeOnly(20, 55)],
            PreStartMessageDelay = TimeSpan.FromMinutes(5),
            TaskDuration = TimeSpan.FromMinutes(3),
            Lots = lots.Select((lot, index) => new ItemRainLot { ItemGroup = lot.Group, ItemNumber = lot.Number, Level = lot.Level, Count = lot.Count, DelaySeconds = index * 10 }).ToList(),
        };
    }
}
