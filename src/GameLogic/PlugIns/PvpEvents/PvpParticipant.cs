// <copyright file="PvpParticipant.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlugIns.PvpEvents;

/// <summary>
/// A participant of a PvP event.
/// </summary>
public class PvpParticipant
{
    /// <summary>
    /// Initializes a new instance of the <see cref="PvpParticipant"/> class.
    /// </summary>
    /// <param name="player">The player.</param>
    public PvpParticipant(Player player)
    {
        this.Player = player;
    }

    /// <summary>
    /// Gets the player.
    /// </summary>
    public Player Player { get; }

    /// <summary>
    /// Gets or sets the team, starting with 1; 0 for an event without teams.
    /// </summary>
    public int Team { get; set; }

    /// <summary>
    /// Gets or sets the number of kills.
    /// </summary>
    public int Kills { get; set; }

    /// <summary>
    /// Gets or sets the number of deaths.
    /// </summary>
    public int Deaths { get; set; }
}
