// <copyright file="ResetExperiencePlugInTest.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Tests;

using MUnique.OpenMU.GameLogic;
using MUnique.OpenMU.GameLogic.Attributes;
using MUnique.OpenMU.GameLogic.PlugIns;
using MUnique.OpenMU.GameLogic.Resets;

/// <summary>
/// Tests the <see cref="ResetExperiencePlugIn"/>.
/// </summary>
[TestFixture]
public class ResetExperiencePlugInTest
{
    /// <summary>
    /// Tests that the experience is changed by the tier which contains the resets of the player.
    /// </summary>
    /// <param name="resets">The resets of the player.</param>
    /// <param name="expectedExperience">The expected experience of 1000 base experience.</param>
    [TestCase(0, 1000)]
    [TestCase(50, 1000)]
    [TestCase(51, 600)]
    [TestCase(150, 600)]
    [TestCase(200, 400)]
    public async Task ExperienceDependsOnResetsAsync(int resets, double expectedExperience)
    {
        var player = await PlayerTestHelper.CreatePlayerAsync().ConfigureAwait(false);
        player.Attributes![Stats.Resets] = resets;
        var args = new ExperienceCalculationArgs(player, false, 1000);

        await new ResetExperiencePlugIn().CalculateExperienceAsync(player, args).ConfigureAwait(false);

        Assert.That(args.Experience, Is.EqualTo(expectedExperience).Within(0.001));
    }

    /// <summary>
    /// Tests that the master experience doesn't change.
    /// </summary>
    [Test]
    public async Task MasterExperienceDoesNotChangeAsync()
    {
        var player = await PlayerTestHelper.CreatePlayerAsync().ConfigureAwait(false);
        player.Attributes![Stats.Resets] = 200;
        var args = new ExperienceCalculationArgs(player, true, 1000);

        await new ResetExperiencePlugIn().CalculateExperienceAsync(player, args).ConfigureAwait(false);

        Assert.That(args.Experience, Is.EqualTo(1000));
    }
}
