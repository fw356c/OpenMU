// <copyright file="DailyRewardChatCommandPlugInTest.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Tests;

using MUnique.OpenMU.GameLogic.PlugIns.DailyReward;
using MUnique.OpenMU.GameLogic.Rewards;

/// <summary>
/// Tests the <see cref="DailyRewardChatCommandPlugIn"/>.
/// </summary>
[TestFixture]
public class DailyRewardChatCommandPlugInTest
{
    /// <summary>
    /// Tests that the reward of a day is the reward at the day of the month, starting again after the last reward.
    /// </summary>
    /// <param name="day">The day of the month.</param>
    /// <param name="expectedNumber">The expected item number.</param>
    [TestCase(1, 1)]
    [TestCase(3, 3)]
    [TestCase(4, 1)]
    [TestCase(31, 1)]
    public void RewardOfDayCyclesThroughTheRewards(int day, short expectedNumber)
    {
        var rewards = new List<RewardItem>
        {
            new() { ItemNumber = 1 },
            new() { ItemNumber = 2 },
            new() { ItemNumber = 3 },
        };

        var reward = DailyRewardChatCommandPlugIn.GetRewardOfDay(rewards, new DateTime(2026, 12, day));

        Assert.That(reward!.ItemNumber, Is.EqualTo(expectedNumber));
    }

    /// <summary>
    /// Tests that there is no reward without rewards.
    /// </summary>
    [Test]
    public void NoRewardWithoutRewards()
    {
        Assert.That(DailyRewardChatCommandPlugIn.GetRewardOfDay([], new DateTime(2026, 12, 9)), Is.Null);
    }
}
