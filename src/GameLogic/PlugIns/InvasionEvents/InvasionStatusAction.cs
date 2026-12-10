// <copyright file="InvasionStatusAction.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlugIns.InvasionEvents;

using MUnique.OpenMU.GameLogic.PlugIns.PeriodicTasks;
using MUnique.OpenMU.GameLogic.Views;

/// <summary>
/// Shows the running invasions with their monsters which are alive, for the window of the open source client.
/// </summary>
public class InvasionStatusAction
{
    /// <summary>
    /// Shows the status of the invasions.
    /// </summary>
    /// <param name="player">The player.</param>
    public async ValueTask ShowAsync(Player player)
    {
        if (player.PlayerState.CurrentState != PlayerState.EnteredWorld)
        {
            return;
        }

        var invasions = player.GameContext.PlugInManager.GetActivePlugInsOf<IPeriodicTaskPlugIn>()
            .OfType<IInvasionStatusSource>()
            .Select(source => (Name: UpcomingEvents.GetName(source.GetType(), player.Culture), Monsters: source.GetMonsterCounts(player.GameContext)))
            .Where(invasion => invasion.Monsters.Count > 0)
            .SelectMany(invasion => invasion.Monsters.Select(monster => (invasion.Name, monster)))
            .ToList();
        await player.InvokeViewPlugInAsync<IInvasionStatusViewPlugIn>(p => p.ShowInvasionStatusAsync(invasions)).ConfigureAwait(false);
    }
}
