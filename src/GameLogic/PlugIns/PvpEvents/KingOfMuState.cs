// <copyright file="KingOfMuState.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlugIns.PvpEvents;

using System.Collections.Concurrent;
using MUnique.OpenMU.GameLogic.PlugIns.PeriodicTasks;

/// <summary>
/// The state of the king of MU on a game server.
/// </summary>
public class KingOfMuState : PeriodicTaskGameServerState
{
    /// <summary>
    /// Initializes a new instance of the <see cref="KingOfMuState"/> class.
    /// </summary>
    /// <param name="context">The context.</param>
    public KingOfMuState(IGameContext context)
        : base(context)
    {
    }

    /// <summary>
    /// Gets or sets the id of the guild which holds the throne.
    /// </summary>
    public uint? OwnerGuildId { get; set; }

    /// <summary>
    /// Gets or sets the name of the guild which holds the throne.
    /// </summary>
    public string? OwnerGuildName { get; set; }

    /// <summary>
    /// Gets or sets the time at which the minutes of the owner were counted the last time.
    /// </summary>
    public DateTime LastCountUtc { get; set; }

    /// <summary>
    /// Gets the minutes during which each guild held the throne, by its id.
    /// </summary>
    public ConcurrentDictionary<uint, (string Name, int Minutes)> GuildMinutes { get; } = new();

    /// <summary>
    /// Gets how often each character took the throne, by its name.
    /// </summary>
    public ConcurrentDictionary<string, int> Captures { get; } = new(StringComparer.OrdinalIgnoreCase);

    /// <inheritdoc />
    public override string Description => "King of MU";
}
