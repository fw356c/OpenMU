// <copyright file="ArenaPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlugIns.PvpEvents;

using System.Runtime.InteropServices;
using MUnique.OpenMU.Interfaces;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// The survivor arena: every participant fights against everybody; at the end, the players with the most kills win.
/// </summary>
[PlugIn]
[Display(Name = nameof(PlugInResources.ArenaPlugIn_Name), Description = nameof(PlugInResources.ArenaPlugIn_Description), ResourceType = typeof(PlugInResources))]
[System.Runtime.InteropServices.Guid("D6A3F8B1-4E92-4C17-9B5D-2A8E6C1F4D39")]
public class ArenaPlugIn : PvpEventPlugInBase<ArenaConfiguration>, ISupportDefaultCustomConfiguration, IDisabledByDefault
{
    /// <inheritdoc />
    public override string EventName => "Arena";

    /// <inheritdoc />
    public override string JoinCommand => ArenaChatCommandPlugIn.Command;

    /// <inheritdoc />
    public virtual object CreateDefaultConfig() => ArenaConfiguration.CreateSurvivor();

    /// <inheritdoc />
    protected override async ValueTask<IReadOnlyCollection<PvpParticipant>> DetermineWinnersAsync(PvpEventState state)
    {
        var winners = state.Participants.Values
            .Where(p => p.Kills > 0)
            .OrderByDescending(p => p.Kills)
            .ThenBy(p => p.Deaths)
            .Take(Math.Max(this.Configuration?.Winners ?? 1, 1))
            .ToList();
        if (winners.Count == 0)
        {
            await state.Context.ShowGlobalLocalizedMessageAsync(MessageType.BlueNormal, nameof(PlayerMessage.ArenaNoWinner), this.EventName).ConfigureAwait(false);
            return winners;
        }

        for (var rank = 0; rank < winners.Count; rank++)
        {
            await state.Context.ShowGlobalLocalizedMessageAsync(MessageType.GoldenCenter, nameof(PlayerMessage.ArenaRank), this.EventName, rank + 1, winners[rank].Player.Name, winners[rank].Kills).ConfigureAwait(false);
        }

        return winners;
    }
}
