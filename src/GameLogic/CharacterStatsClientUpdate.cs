// <copyright file="CharacterStatsClientUpdate.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic;

using MUnique.OpenMU.GameLogic.Views.Character;
using MUnique.OpenMU.GameLogic.Views.Inventory;
using MUnique.OpenMU.GameLogic.Views.World;

/// <summary>
/// Shows the client the changed base stats and level up points of the character of a player, e.g. after its points
/// were given back.
/// </summary>
public static class CharacterStatsClientUpdate
{
    /// <summary>
    /// Shows the client the base stats and level up points of the selected character.
    /// A client without a message to update the base stats while playing, like the original season 6 client, gets the
    /// complete character information again, and the character is warped to its position to be shown again.
    /// </summary>
    /// <param name="player">The player.</param>
    public static async ValueTask UpdateAsync(Player player)
    {
        if (player.ViewPlugIns.GetPlugIn<IUpdateCharacterBaseStatsPlugIn>() is not null)
        {
            await player.InvokeViewPlugInAsync<IUpdateCharacterBaseStatsPlugIn>(p => p.UpdateCharacterBaseStatsAsync()).ConfigureAwait(false);
            await player.InvokeViewPlugInAsync<IUpdateLevelPlugIn>(p => p.UpdateLevelAsync()).ConfigureAwait(false);
            return;
        }

        await player.InvokeViewPlugInAsync<IObjectsOutOfScopePlugIn>(p => p.ObjectsOutOfScopeAsync(player.GetAsEnumerable())).ConfigureAwait(false);
        await player.InvokeViewPlugInAsync<IUpdateCharacterStatsPlugIn>(p => p.UpdateCharacterStatsAsync()).ConfigureAwait(false);
        await player.InvokeViewPlugInAsync<IUpdateInventoryListPlugIn>(p => p.UpdateInventoryListAsync()).ConfigureAwait(false);
        await player.InvokeViewPlugInAsync<IUpdateLevelPlugIn>(p => p.UpdateLevelAsync()).ConfigureAwait(false);
        if (player.CurrentMap is { } map)
        {
            var currentGate = new Persistence.BasicModel.ExitGate
            {
                Map = map.Definition,
                X1 = player.Position.X,
                X2 = player.Position.X,
                Y1 = player.Position.Y,
                Y2 = player.Position.Y,
            };
            await player.WarpToAsync(currentGate).ConfigureAwait(false);
        }
    }
}
