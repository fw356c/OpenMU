// <copyright file="PartyCodeTest.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Tests;

using MUnique.OpenMU.GameLogic;
using MUnique.OpenMU.GameLogic.PlayerActions.Party;

/// <summary>
/// Tests the party codes of the chat commands /setparty and /joinparty.
/// </summary>
[TestFixture]
public class PartyCodeTest
{
    /// <summary>
    /// Tests that a player joins the party of the player which set the code, which is created when it doesn't exist.
    /// </summary>
    [Test]
    public async ValueTask JoinsPartyByCodeAsync()
    {
        var owner = await CreatePlayerAsync().ConfigureAwait(false);
        var friend = await CreatePlayerAsync(owner.GameContext).ConfigureAwait(false);
        var code = Guid.NewGuid().ToString("N");
        Assert.That(PartyCodes.TrySetCode(owner, code), Is.True);

        var joined = await new JoinPartyByCodeAction().JoinAsync(friend, code).ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(joined, Is.True);
            Assert.That(owner.Party, Is.Not.Null);
            Assert.That(friend.Party, Is.SameAs(owner.Party));
        });
    }

    /// <summary>
    /// Tests that another player in the game can't take a code which is used.
    /// </summary>
    [Test]
    public async ValueTask CodeInUseCantBeTakenAsync()
    {
        var owner = await CreatePlayerAsync().ConfigureAwait(false);
        var other = await CreatePlayerAsync(owner.GameContext).ConfigureAwait(false);
        var code = Guid.NewGuid().ToString("N");
        PartyCodes.TrySetCode(owner, code);

        Assert.Multiple(() =>
        {
            Assert.That(PartyCodes.TrySetCode(other, code), Is.False);
            Assert.That(PartyCodes.GetOwner(code), Is.SameAs(owner));
        });
    }

    /// <summary>
    /// Tests that an unknown code doesn't join a party.
    /// </summary>
    [Test]
    public async ValueTask UnknownCodeDoesntJoinAsync()
    {
        var player = await CreatePlayerAsync().ConfigureAwait(false);

        Assert.That(await new JoinPartyByCodeAction().JoinAsync(player, Guid.NewGuid().ToString("N")).ConfigureAwait(false), Is.False);
        Assert.That(player.Party, Is.Null);
    }

    private static async ValueTask<Player> CreatePlayerAsync(IGameContext? gameContext = null)
    {
        var player = await PlayerTestHelper.CreatePlayerAsync(gameContext ?? GameContextTestHelper.CreateGameContext()).ConfigureAwait(false);
        await player.PlayerState.TryAdvanceToAsync(PlayerState.EnteredWorld).ConfigureAwait(false);
        return player;
    }
}
