// <copyright file="AutoStatPointsTest.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Tests;

using MUnique.OpenMU.GameLogic.Attributes;
using MUnique.OpenMU.GameLogic.PlugIns.ChatCommands;

/// <summary>
/// Tests the automatic stat points of <see cref="AutoStatPoints"/>, which are set by the chat command /auto.
/// </summary>
[TestFixture]
public class AutoStatPointsTest
{
    /// <summary>
    /// Tests that the available points are added to the stat until it reaches the target, and that the target is removed then.
    /// </summary>
    [Test]
    public async ValueTask PointsAreAddedUntilTargetIsReachedAsync()
    {
        var player = await PlayerTestHelper.CreatePlayerAsync().ConfigureAwait(false);
        var character = player.SelectedCharacter!;

        // The targets are kept per character id, so the test needs its own character.
        character.Id = Guid.NewGuid();
        var energy = (int)player.Attributes![Stats.BaseEnergy];
        AutoStatPoints.SetTarget(player, Stats.BaseEnergy, energy + 30);

        character.LevelUpPoints = 20;
        await AutoStatPoints.DistributeAsync(player).ConfigureAwait(false);
        Assert.That(player.Attributes[Stats.BaseEnergy], Is.EqualTo(energy + 20));
        Assert.That(character.LevelUpPoints, Is.EqualTo(0));

        character.LevelUpPoints = 25;
        await AutoStatPoints.DistributeAsync(player).ConfigureAwait(false);
        Assert.That(player.Attributes[Stats.BaseEnergy], Is.EqualTo(energy + 30));
        Assert.That(character.LevelUpPoints, Is.EqualTo(15));

        await AutoStatPoints.DistributeAsync(player).ConfigureAwait(false);
        Assert.Multiple(() =>
        {
            Assert.That(character.LevelUpPoints, Is.EqualTo(15), "The target was reached, so no more points are added.");
            Assert.That(AutoStatPoints.RemoveTarget(player, Stats.BaseEnergy), Is.False, "The target is removed when it's reached.");
        });
    }
}
