// <copyright file="PvpEventState.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlugIns.PvpEvents;

using System.Collections.Concurrent;
using MUnique.OpenMU.GameLogic.PlugIns.PeriodicTasks;

/// <summary>
/// The state of a PvP event on a game server.
/// </summary>
public class PvpEventState : PeriodicTaskGameServerState
{
    /// <summary>
    /// Initializes a new instance of the <see cref="PvpEventState"/> class.
    /// </summary>
    /// <param name="context">The context.</param>
    public PvpEventState(IGameContext context)
        : base(context)
    {
    }

    /// <summary>
    /// Gets the participants.
    /// </summary>
    public ConcurrentDictionary<Player, PvpParticipant> Participants { get; } = new();

    /// <summary>
    /// Gets or sets a value indicating whether players can register.
    /// </summary>
    public bool IsRegistrationOpen { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the participants fight.
    /// </summary>
    public bool IsFighting { get; set; }

    /// <summary>
    /// Gets the participant of the player during the fight, if it takes part.
    /// </summary>
    /// <param name="player">The player.</param>
    /// <returns>The participant, or <c>null</c>.</returns>
    public PvpParticipant? GetFighter(Player player) => this.IsFighting && this.Participants.TryGetValue(player, out var participant) ? participant : null;
}
