// <copyright file="QuizGameServerState.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlugIns.AutomaticEvents;

using MUnique.OpenMU.GameLogic.PlugIns.PeriodicTasks;

/// <summary>
/// The state of the quiz on a game server.
/// </summary>
public class QuizGameServerState : PeriodicTaskGameServerState
{
    /// <summary>
    /// Initializes a new instance of the <see cref="QuizGameServerState"/> class.
    /// </summary>
    /// <param name="context">The context.</param>
    public QuizGameServerState(IGameContext context)
        : base(context)
    {
    }

    /// <summary>
    /// Gets or sets the question of the running quiz; <c>null</c> when no quiz runs or it was answered.
    /// </summary>
    public QuizQuestion? Question { get; set; }

    /// <summary>
    /// Gets or sets the time at which the question was announced the last time.
    /// </summary>
    public DateTime LastAnnouncementUtc { get; set; }

    /// <inheritdoc />
    public override string Description => "Quiz";
}
