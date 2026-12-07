// <copyright file="MuHelperTest.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Tests;

using MUnique.OpenMU.GameLogic;
using MUnique.OpenMU.GameLogic.Attributes;
using MUnique.OpenMU.GameLogic.MuHelper;

/// <summary>
/// Tests the <see cref="MuHelper"/>.
/// </summary>
[TestFixture]
public class MuHelperTest
{
    private static readonly TimeSpan PayInterval = TimeSpan.FromMilliseconds(20);

    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(5);

    /// <summary>
    /// Tests that a free helper keeps running after its pay interval and can be stopped.
    /// Before, it stopped itself at the first pay interval and waited for its own loop forever,
    /// so that the next stop request of the client blocked the player.
    /// </summary>
    [Test]
    public async ValueTask FreeHelperKeepsRunningAndCanBeStoppedAsync()
    {
        var (player, helper) = await CreateHelperAsync(new List<int>()).ConfigureAwait(false);
        Assert.That(await helper.TryStartAsync().ConfigureAwait(false), Is.True);

        await Task.Delay(PayInterval * 10).ConfigureAwait(false);
        Assert.That(player.Attributes![Stats.IsMuHelperActive], Is.EqualTo(1), "A free helper keeps running.");

        await helper.StopAsync().AsTask().WaitAsync(Timeout).ConfigureAwait(false);
        Assert.That(player.Attributes[Stats.IsMuHelperActive], Is.EqualTo(0));
    }

    /// <summary>
    /// Tests that a helper which can't be paid stops itself and that a stop request afterwards doesn't block.
    /// </summary>
    [Test]
    public async ValueTask UnpaidHelperStopsItselfWithoutBlockingAsync()
    {
        var (player, helper) = await CreateHelperAsync(new List<int> { 1_000_000 }).ConfigureAwait(false);
        player.Attributes![Stats.Level] = 0;
        Assert.That(await helper.TryStartAsync().ConfigureAwait(false), Is.True);

        // From now on, the helper costs more money than the character has.
        player.Attributes[Stats.Level] = 100;

        await Task.Delay(PayInterval * 10).ConfigureAwait(false);
        Assert.That(player.Attributes[Stats.IsMuHelperActive], Is.EqualTo(0), "The helper stops itself without money.");

        await helper.StopAsync().AsTask().WaitAsync(Timeout).ConfigureAwait(false);
        Assert.That(player.Attributes[Stats.IsMuHelperActive], Is.EqualTo(0));
    }

    private static async ValueTask<(Player Player, MuHelper Helper)> CreateHelperAsync(IList<int> costPerStage)
    {
        var player = await PlayerTestHelper.CreatePlayerAsync().ConfigureAwait(false);
        player.GameContext.FeaturePlugIns.AddPlugIn(
            new MuHelperFeaturePlugIn
            {
                Configuration = new MuHelperConfiguration
                {
                    CostPerStage = costPerStage,
                    PayInterval = PayInterval,
                    MinLevel = 0,
                },
            },
            true);
        return (player, new MuHelper(player));
    }
}
