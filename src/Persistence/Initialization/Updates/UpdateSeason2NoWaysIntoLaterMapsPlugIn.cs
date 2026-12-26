// <copyright file="UpdateSeason2NoWaysIntoLaterMapsPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Updates;

using System.Runtime.InteropServices;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// Removes the ways into the maps of later seasons from a Season 2 database: the portals (enter gates) of the maps
/// of Season 2 which lead into an inactive map, e.g. the portal of Atlans and Devias to Elbeland, the one of Devias
/// to Raklion and the one of Aida to Karutan, and the warps of the move window to inactive maps.
/// The Season 2 client doesn't know these maps, so a player who walks into such a portal gets a black screen.
/// The maps themselves stay, as events and other code may reference them.
/// </summary>
[PlugIn]
[Display(Name = nameof(MUnique.OpenMU.Persistence.Initialization.Properties.PlugInResources.UpdateSeason2NoWaysIntoLaterMapsPlugIn_Name), Description = nameof(MUnique.OpenMU.Persistence.Initialization.Properties.PlugInResources.UpdateSeason2NoWaysIntoLaterMapsPlugIn_Description), ResourceType = typeof(MUnique.OpenMU.Persistence.Initialization.Properties.PlugInResources))]
[Guid("3F7C2A91-58D4-4E0B-A6C3-9B1E7D24F805")]
public class UpdateSeason2NoWaysIntoLaterMapsPlugIn : UpdatePlugInBase
{
    /// <summary>
    /// The plug-in name.
    /// </summary>
    internal const string PlugInName = "Update Season 2: no portals into later maps";

    /// <summary>
    /// The plug-in description.
    /// </summary>
    internal const string PlugInDescription = "This update removes the portals and the warps which lead into inactive maps of later seasons, e.g. the portal of Atlans to Elbeland, which showed a black screen. The maps stay.";

    /// <inheritdoc />
    public override string Name => PlugInName;

    /// <inheritdoc />
    public override string Description => PlugInDescription;

    /// <inheritdoc />
    public override string DataInitializationKey => VersionSeason2.DataInitialization.Id;

    /// <inheritdoc />
    public override bool IsMandatory => true;

    /// <inheritdoc />
    public override DateTime CreatedAt => new(2026, 12, 26, 12, 0, 0, DateTimeKind.Utc);

    /// <summary>
    /// Removes the enter gates of the active maps which lead into an inactive map, and the warps to inactive maps.
    /// </summary>
    /// <param name="context">The persistence context.</param>
    /// <param name="gameConfiguration">The game configuration.</param>
    /// <returns>The task.</returns>
    internal static async ValueTask RemoveWaysIntoInactiveMapsAsync(IContext context, GameConfiguration gameConfiguration)
    {
        foreach (var map in gameConfiguration.Maps.Where(m => m.IsActive))
        {
            foreach (var gate in map.EnterGates.Where(g => g.TargetGate?.Map?.IsActive == false).ToList())
            {
                map.EnterGates.Remove(gate);
                await context.DeleteAsync(gate).ConfigureAwait(false);
            }
        }

        foreach (var warp in gameConfiguration.WarpList.Where(w => w.Gate?.Map?.IsActive == false).ToList())
        {
            gameConfiguration.WarpList.Remove(warp);
            await context.DeleteAsync(warp).ConfigureAwait(false);
        }
    }

    /// <inheritdoc />
    protected override async ValueTask ApplyAsync(IContext context, GameConfiguration gameConfiguration)
    {
        await RemoveWaysIntoInactiveMapsAsync(context, gameConfiguration).ConfigureAwait(false);
    }
}
