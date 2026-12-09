// <copyright file="TeamVsTeamPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlugIns.PvpEvents;

using System.Runtime.InteropServices;
using MUnique.OpenMU.GameLogic.Attributes;
using MUnique.OpenMU.Interfaces;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// Team vs team (TvT): the participants are divided into a blue and a red team, alternately by their resets, so that the
/// teams are even; each kill of an enemy counts for the team. At the end, the players of the team with more kills win.
/// </summary>
[PlugIn]
[Display(Name = nameof(PlugInResources.TeamVsTeamPlugIn_Name), Description = nameof(PlugInResources.TeamVsTeamPlugIn_Description), ResourceType = typeof(PlugInResources))]
[System.Runtime.InteropServices.Guid("B2E8D4A6-1F37-4C59-8A16-5D9C3E7F2B48")]
public class TeamVsTeamPlugIn : PvpEventPlugInBase<TeamVsTeamConfiguration>, ISupportDefaultCustomConfiguration, IDisabledByDefault
{
    private const int BlueTeam = 1;

    private const int RedTeam = 2;

    /// <inheritdoc />
    public override string EventName => "TvT";

    /// <inheritdoc />
    public override string JoinCommand => TeamVsTeamChatCommandPlugIn.Command;

    /// <inheritdoc />
    public object CreateDefaultConfig() => TeamVsTeamConfiguration.CreateDefault();

    /// <inheritdoc />
    protected override void AssignTeams(IReadOnlyList<PvpParticipant> participants)
    {
        var team = BlueTeam;
        foreach (var participant in participants.OrderByDescending(p => p.Player.Attributes?[Stats.Resets] ?? 0).ThenByDescending(p => p.Player.Level))
        {
            participant.Team = team;
            team = team == BlueTeam ? RedTeam : BlueTeam;
        }
    }

    /// <inheritdoc />
    protected override (byte X1, byte Y1, byte X2, byte Y2) GetStartArea(PvpParticipant participant, TeamVsTeamConfiguration configuration)
    {
        // Each team starts at an end of the area.
        var depth = (byte)Math.Max(1, (configuration.Y2 - configuration.Y1) / 6);
        return participant.Team == BlueTeam
            ? (configuration.X1, configuration.Y1, configuration.X2, (byte)(configuration.Y1 + depth))
            : (configuration.X1, (byte)(configuration.Y2 - depth), configuration.X2, configuration.Y2);
    }

    /// <inheritdoc />
    protected override async ValueTask OnKillAsync(PvpEventState state, PvpParticipant killer, PvpParticipant killed)
    {
        var (blue, red) = GetScore(state);
        foreach (var participant in state.Participants.Values)
        {
            await participant.Player.ShowLocalizedBlueMessageAsync(nameof(PlayerMessage.TeamVsTeamScore), blue, red).ConfigureAwait(false);
        }
    }

    /// <inheritdoc />
    protected override async ValueTask<IReadOnlyCollection<PvpParticipant>> DetermineWinnersAsync(PvpEventState state)
    {
        var (blue, red) = GetScore(state);
        if (blue == red)
        {
            await state.Context.ShowGlobalLocalizedMessageAsync(MessageType.GoldenCenter, nameof(PlayerMessage.TeamVsTeamDraw), blue, red).ConfigureAwait(false);
            return [];
        }

        var winnerTeam = blue > red ? BlueTeam : RedTeam;
        await state.Context.ShowGlobalLocalizedMessageAsync(MessageType.GoldenCenter, winnerTeam == BlueTeam ? nameof(PlayerMessage.TeamVsTeamBlueWins) : nameof(PlayerMessage.TeamVsTeamRedWins), blue, red).ConfigureAwait(false);
        return state.Participants.Values.Where(p => p.Team == winnerTeam).ToList();
    }

    private static (int Blue, int Red) GetScore(PvpEventState state)
        => (state.Participants.Values.Where(p => p.Team == BlueTeam).Sum(p => p.Kills), state.Participants.Values.Where(p => p.Team == RedTeam).Sum(p => p.Kills));
}
