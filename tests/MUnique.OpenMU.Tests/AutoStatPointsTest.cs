// <copyright file="AutoStatPointsTest.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Tests;

using Moq;
using MUnique.OpenMU.AttributeSystem;
using MUnique.OpenMU.GameLogic.Attributes;
using MUnique.OpenMU.GameLogic.PlugIns.ChatCommands;
using MUnique.OpenMU.GameLogic.Views;
using MUnique.OpenMU.Interfaces;

/// <summary>
/// Tests the automatic stat points of <see cref="AutoStatPoints"/>, which are set by the chat command /auto.
/// </summary>
[TestFixture]
public class AutoStatPointsTest
{
    /// <summary>
    /// Tests that the available points are added to the stat until it reaches the target, and that the target stays.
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
            Assert.That(AutoStatPoints.GetTargets(player), Does.ContainKey(Stats.BaseEnergy), "The target stays, so that the points are added again after a reset.");
        });
    }

    /// <summary>
    /// Tests that the points are split evenly between several stats, and that the rest of a stat which needs
    /// less goes to the others.
    /// </summary>
    [Test]
    public async ValueTask PointsAreSplitBetweenStatsAsync()
    {
        var player = await PlayerTestHelper.CreatePlayerAsync().ConfigureAwait(false);
        var character = player.SelectedCharacter!;
        character.Id = Guid.NewGuid();
        var attributes = player.Attributes!;
        var strength = (int)attributes[Stats.BaseStrength];
        var agility = (int)attributes[Stats.BaseAgility];
        var energy = (int)attributes[Stats.BaseEnergy];
        AutoStatPoints.SetTarget(player, Stats.BaseStrength, strength + 1000);
        AutoStatPoints.SetTarget(player, Stats.BaseAgility, agility + 1000);
        AutoStatPoints.SetTarget(player, Stats.BaseEnergy, energy + 5);

        character.LevelUpPoints = 45;
        await AutoStatPoints.DistributeAsync(player).ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(attributes[Stats.BaseEnergy], Is.EqualTo(energy + 5), "Energy needs only 5.");
            Assert.That(attributes[Stats.BaseStrength], Is.EqualTo(strength + 20));
            Assert.That(attributes[Stats.BaseAgility], Is.EqualTo(agility + 20));
            Assert.That(character.LevelUpPoints, Is.EqualTo(0));
        });
    }

    /// <summary>
    /// Tests that single points which can't be split evenly go to the stats in turns.
    /// </summary>
    [Test]
    public async ValueTask SinglePointsGoToStatsInTurnsAsync()
    {
        var player = await PlayerTestHelper.CreatePlayerAsync().ConfigureAwait(false);
        var character = player.SelectedCharacter!;
        character.Id = Guid.NewGuid();
        var attributes = player.Attributes!;
        var strength = (int)attributes[Stats.BaseStrength];
        var agility = (int)attributes[Stats.BaseAgility];
        AutoStatPoints.SetTarget(player, Stats.BaseStrength, strength + 1000);
        AutoStatPoints.SetTarget(player, Stats.BaseAgility, agility + 1000);

        for (var i = 0; i < 4; i++)
        {
            character.LevelUpPoints = 1;
            await AutoStatPoints.DistributeAsync(player).ConfigureAwait(false);
        }

        Assert.Multiple(() =>
        {
            Assert.That(attributes[Stats.BaseStrength], Is.EqualTo(strength + 2));
            Assert.That(attributes[Stats.BaseAgility], Is.EqualTo(agility + 2));
        });
    }

    /// <summary>
    /// Tests that a stat at the maximum which its character class configures gets no more points and no message, although
    /// the target is higher: otherwise the player would be told about the maximum after each kill.
    /// </summary>
    [Test]
    public async ValueTask StatAtConfiguredMaximumIsLeftAloneAsync()
    {
        var player = await PlayerTestHelper.CreatePlayerAsync().ConfigureAwait(false);
        var character = player.SelectedCharacter!;
        character.Id = Guid.NewGuid();
        var energy = (int)player.Attributes![Stats.BaseEnergy];
        var energyDefinition = character.CharacterClass!.GetStatAttribute(Stats.BaseEnergy)!;
        energyDefinition.Attribute = new AttributeDefinition(Stats.BaseEnergy.Id, "Base Energy", string.Empty) { MaximumValue = energy + 10 };
        AutoStatPoints.SetTarget(player, Stats.BaseEnergy, energy + 1000);

        character.LevelUpPoints = 30;
        await AutoStatPoints.DistributeAsync(player).ConfigureAwait(false);
        Assert.That(player.Attributes[Stats.BaseEnergy], Is.EqualTo(energy + 10));

        var messages = Mock.Get(player.ViewPlugIns.GetPlugIn<IShowMessagePlugIn>()!);
        messages.Invocations.Clear();
        await AutoStatPoints.DistributeAsync(player).ConfigureAwait(false);
        Assert.Multiple(() =>
        {
            Assert.That(character.LevelUpPoints, Is.EqualTo(20));
            Assert.That(messages.Invocations, Is.Empty);
        });
    }
}
