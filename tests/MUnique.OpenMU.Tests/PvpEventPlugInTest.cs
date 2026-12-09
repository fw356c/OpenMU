// <copyright file="PvpEventPlugInTest.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Tests;

using System.ComponentModel;
using MUnique.OpenMU.GameLogic;
using MUnique.OpenMU.GameLogic.Attributes;
using MUnique.OpenMU.GameLogic.PlugIns;
using MUnique.OpenMU.GameLogic.PlugIns.PvpEvents;

/// <summary>
/// Tests the PvP events, by the <see cref="TeamVsTeamPlugIn"/>.
/// </summary>
[TestFixture]
public class PvpEventPlugInTest
{
    /// <summary>
    /// Tests that the teams are assigned alternately by the resets, so that they are even.
    /// </summary>
    [Test]
    public async Task TeamsAreAssignedAlternatelyByResetsAsync()
    {
        var plugIn = new TestTeamVsTeamPlugIn();
        var participants = new List<PvpParticipant>();
        foreach (var resets in new[] { 10, 50, 30, 20 })
        {
            var player = await PlayerTestHelper.CreatePlayerAsync().ConfigureAwait(false);
            player.Attributes![Stats.Resets] = resets;
            participants.Add(new PvpParticipant(player));
        }

        plugIn.Assign(participants);

        // 50 and 20 are blue, 30 and 10 are red.
        Assert.That(participants.Select(p => p.Team), Is.EqualTo(new[] { 2, 1, 2, 1 }));
    }

    /// <summary>
    /// Tests that fighters of the same team can't damage each other, that kills between fighters give no player killer
    /// penalty, and that a kill counts for the killer.
    /// </summary>
    [Test]
    public async Task FightersOfATeamDontDamageEachOtherAndKillsCountAsync()
    {
        var plugIn = new TestTeamVsTeamPlugIn();
        var blue1 = await PlayerTestHelper.CreatePlayerAsync().ConfigureAwait(false);
        var gameContext = blue1.GameContext;
        var blue2 = await PlayerTestHelper.CreatePlayerAsync(gameContext).ConfigureAwait(false);
        var red = await PlayerTestHelper.CreatePlayerAsync(gameContext).ConfigureAwait(false);
        var outsider = await PlayerTestHelper.CreatePlayerAsync(gameContext).ConfigureAwait(false);
        var state = plugIn.GetState(gameContext);
        state.Participants.Clear();
        state.Participants[blue1] = new PvpParticipant(blue1) { Team = 1 };
        state.Participants[blue2] = new PvpParticipant(blue2) { Team = 1 };
        state.Participants[red] = new PvpParticipant(red) { Team = 2 };
        state.IsFighting = true;

        var sameTeam = new CancelEventArgs();
        plugIn.CheckAttack(blue1, blue2, sameTeam);
        var otherTeam = new CancelEventArgs();
        plugIn.CheckAttack(blue1, red, otherTeam);
        var fighters = new PlayerKillPenaltyExemptionArgs();
        plugIn.CheckExemption(blue1, red, fighters);
        var withOutsider = new PlayerKillPenaltyExemptionArgs();
        plugIn.CheckExemption(blue1, outsider, withOutsider);
        await plugIn.AttackableGotKilledAsync(red, blue1).ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(sameTeam.Cancel, Is.True);
            Assert.That(otherTeam.Cancel, Is.False);
            Assert.That(fighters.IsExempted, Is.True);
            Assert.That(withOutsider.IsExempted, Is.False);
            Assert.That(state.Participants[blue1].Kills, Is.EqualTo(1));
            Assert.That(state.Participants[red].Deaths, Is.EqualTo(1));
        });

        state.IsFighting = false;
        state.Participants.Clear();
    }

    private sealed class TestTeamVsTeamPlugIn : TeamVsTeamPlugIn
    {
        public void Assign(IReadOnlyList<PvpParticipant> participants) => this.AssignTeams(participants);

        public PvpEventState GetState(IGameContext gameContext) => this.GetStateByGameContext(gameContext);
    }
}
