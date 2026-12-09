// <copyright file="DailyRewardConfiguration.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlugIns.DailyReward;

using MUnique.OpenMU.GameLogic.Rewards;

/// <summary>
/// The configuration of the <see cref="DailyRewardChatCommandPlugIn"/>.
/// </summary>
public class DailyRewardConfiguration
{
    /// <summary>
    /// Gets or sets the rewards: the first one on the first day of the month, the second one on the second day, and so
    /// on; after the last one, it starts again with the first one.
    /// </summary>
    [Display(ResourceType = typeof(PlugInResources), Name = nameof(PlugInResources.DailyRewardConfiguration_Rewards_Name))]
    public IList<RewardItem> Rewards { get; set; } = CreateDefaultRewards();

    /// <summary>
    /// Creates the default rewards of a week: the jewels of bless, soul, chaos, life and creation, and the boxes of
    /// kundun +1 and +3.
    /// </summary>
    /// <returns>The default rewards.</returns>
    public static IList<RewardItem> CreateDefaultRewards() =>
    [
        new() { ItemGroup = 14, ItemNumber = 13 },
        new() { ItemGroup = 14, ItemNumber = 14 },
        new() { ItemGroup = 12, ItemNumber = 15 },
        new() { ItemGroup = 14, ItemNumber = 16 },
        new() { ItemGroup = 14, ItemNumber = 22 },
        new() { ItemGroup = 14, ItemNumber = 11, Level = 8 },
        new() { ItemGroup = 14, ItemNumber = 11, Level = 10 },
    ];
}
