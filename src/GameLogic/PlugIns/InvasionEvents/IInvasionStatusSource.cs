// <copyright file="IInvasionStatusSource.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlugIns.InvasionEvents;

/// <summary>
/// An invasion which tells which of its monsters are alive, and can be started now.
/// </summary>
public interface IInvasionStatusSource
{
    /// <summary>
    /// Gets the monsters of the invasion which runs on the game context, by map and kind, with how many of them are alive.
    /// </summary>
    /// <param name="gameContext">The game context.</param>
    /// <returns>The counts; empty, if the invasion doesn't run.</returns>
    IReadOnlyList<InvasionMonsterCount> GetMonsterCounts(IGameContext gameContext);

    /// <summary>
    /// Starts the invasion now, as if its time had come.
    /// </summary>
    void ForceStart();
}
