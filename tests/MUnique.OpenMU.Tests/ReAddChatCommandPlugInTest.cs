// <copyright file="ReAddChatCommandPlugInTest.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Tests;

using MUnique.OpenMU.GameLogic.Attributes;
using MUnique.OpenMU.GameLogic.PlugIns.ChatCommands;

/// <summary>
/// Tests the <see cref="ReAddChatCommandPlugIn"/>.
/// </summary>
[TestFixture]
public class ReAddChatCommandPlugInTest
{
    /// <summary>
    /// Tests that the points of the stats are given back, except the ones of the command.
    /// </summary>
    [Test]
    public async Task GivesBackPointsAndKeepsCommandAsync()
    {
        var player = await PlayerTestHelper.CreatePlayerAsync().ConfigureAwait(false);
        player.Attributes![Stats.BaseStrength] = 128;
        player.Attributes[Stats.BaseEnergy] = 60;
        player.Attributes[Stats.BaseLeadership] = 50;
        player.SelectedCharacter!.LevelUpPoints = 5;
        AutoStatPoints.SetTarget(player, Stats.BaseStrength, 500);

        await new ReAddChatCommandPlugIn().HandleCommandAsync(player, "/readd").ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(player.SelectedCharacter.LevelUpPoints, Is.EqualTo(5 + 100 + 50));
            Assert.That(player.Attributes[Stats.BaseStrength], Is.EqualTo(28));
            Assert.That(player.Attributes[Stats.BaseEnergy], Is.EqualTo(10));
            Assert.That(player.Attributes[Stats.BaseLeadership], Is.EqualTo(50));
            Assert.That(AutoStatPoints.GetTargets(player), Is.Empty);
        });
    }
}
