// <copyright file="IInvasionStatusViewPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.Views;

using MUnique.OpenMU.GameLogic.PlugIns.InvasionEvents;

/// <summary>
/// The view of the running invasions, for a client which has a window for them.
/// </summary>
public interface IInvasionStatusViewPlugIn : IViewPlugIn
{
    /// <summary>
    /// Shows the monsters of the running invasions, with how many of them are alive.
    /// </summary>
    /// <param name="monsters">The monsters, each with the name of its invasion; empty, if no invasion runs.</param>
    ValueTask ShowInvasionStatusAsync(IReadOnlyList<(string Invasion, InvasionMonsterCount Monsters)> monsters);
}
