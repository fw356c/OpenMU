// <copyright file="AutoResetTest.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Tests;

using MUnique.OpenMU.GameLogic;
using MUnique.OpenMU.GameLogic.Attributes;
using MUnique.OpenMU.GameLogic.Resets;

/// <summary>
/// Tests the automatic reset of <see cref="AutoReset"/>, which is turned on by the chat command /autoreset.
/// </summary>
[TestFixture]
public class AutoResetTest
{
    /// <summary>
    /// Tests that a character with automatic reset is reset when it reaches the required level, and not before.
    /// </summary>
    [Test]
    public async ValueTask ResetsAtRequiredLevelAsync()
    {
        var player = await CreatePlayerAsync(requiredMoney: 0).ConfigureAwait(false);
        Assert.That(AutoReset.Toggle(player), Is.True);

        player.Attributes![Stats.Level] = 349;
        await AutoReset.TryResetAsync(player).ConfigureAwait(false);
        Assert.That(player.Attributes[Stats.Resets], Is.EqualTo(0));

        player.Attributes[Stats.Level] = 350;
        await AutoReset.TryResetAsync(player).ConfigureAwait(false);
        Assert.Multiple(() =>
        {
            Assert.That(player.Attributes[Stats.Resets], Is.EqualTo(1));
            Assert.That(player.Attributes[Stats.Level], Is.EqualTo(1));
            Assert.That(AutoReset.IsEnabled(player), Is.True, "It stays on for the next resets.");
        });
    }

    /// <summary>
    /// Tests that the automatic reset is turned off when the reset fails, e.g. because of missing money.
    /// </summary>
    [Test]
    public async ValueTask FailedResetTurnsAutomaticResetOffAsync()
    {
        var player = await CreatePlayerAsync(requiredMoney: 1_000_000).ConfigureAwait(false);
        player.Money = 0;
        AutoReset.Toggle(player);
        player.Attributes![Stats.Level] = 350;

        await AutoReset.TryResetAsync(player).ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(player.Attributes[Stats.Resets], Is.EqualTo(0));
            Assert.That(AutoReset.IsEnabled(player), Is.False);
        });
    }

    /// <summary>
    /// Tests that the chat command toggles the automatic reset.
    /// </summary>
    [Test]
    public async ValueTask ToggleTurnsOnAndOffAsync()
    {
        var player = await CreatePlayerAsync(requiredMoney: 0).ConfigureAwait(false);
        Assert.That(AutoReset.Toggle(player), Is.True);
        Assert.That(AutoReset.Toggle(player), Is.False);
        Assert.That(AutoReset.IsEnabled(player), Is.False);
    }

    /// <summary>
    /// Tests that "/reset auto" turns on the automatic reset with the targets of the stats, and "/reset auto off" turns both off.
    /// </summary>
    [Test]
    public async ValueTask ResetAutoCommandSetsTargetsAsync()
    {
        var player = await CreatePlayerAsync(requiredMoney: 0).ConfigureAwait(false);
        var command = new ResetChatCommandPlugIn();

        await command.HandleCommandAsync(player, "/reset auto 100 200 300 400").ConfigureAwait(false);

        var targets = GameLogic.PlugIns.ChatCommands.AutoStatPoints.GetTargets(player);
        Assert.Multiple(() =>
        {
            Assert.That(AutoReset.IsEnabled(player), Is.True);
            Assert.That(targets[Stats.BaseStrength], Is.EqualTo(100));
            Assert.That(targets[Stats.BaseEnergy], Is.EqualTo(400));
        });

        await command.HandleCommandAsync(player, "/reset auto off").ConfigureAwait(false);
        Assert.Multiple(() =>
        {
            Assert.That(AutoReset.IsEnabled(player), Is.False);
            Assert.That(GameLogic.PlugIns.ChatCommands.AutoStatPoints.GetTargets(player), Is.Empty);
        });
    }

    private static async ValueTask<Player> CreatePlayerAsync(int requiredMoney)
    {
        var player = await PlayerTestHelper.CreatePlayerAsync().ConfigureAwait(false);

        // The automatic reset is kept per character id, so each test needs its own character.
        player.SelectedCharacter!.Id = Guid.NewGuid();
        player.GameContext.FeaturePlugIns.AddPlugIn(
            new ResetFeaturePlugIn
            {
                Configuration = new ResetConfiguration
                {
                    RequiredLevel = 350,
                    LevelAfterReset = 1,
                    RequiredMoney = requiredMoney,
                    MoveHome = false,
                    LogOut = false,
                    ResetStats = false,
                },
            },
            true);
        return player;
    }
}
