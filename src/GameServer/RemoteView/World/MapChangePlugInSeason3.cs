// <copyright file="MapChangePlugInSeason3.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameServer.RemoteView.World;

using System.Runtime.InteropServices;
using MUnique.OpenMU.Network.PlugIns;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// The <see cref="MapChangePlugIn"/> for clients of season 3 and later.
/// </summary>
/// <remarks>
/// The plugin with the highest minimum client version which is not above the version of the client is used.
/// Without this class, the season 2 variant of the map change would be used for season 6 clients, too.
/// </remarks>
[PlugIn]
[Display(Name = nameof(PlugInResources.MapChangePlugInSeason3_Name), Description = nameof(PlugInResources.MapChangePlugInSeason3_Description), ResourceType = typeof(PlugInResources))]
[Guid("CED6EEB3-FAEE-4611-9A10-A23B149D0ECB")]
[MinimumClient(3, 0, ClientLanguage.Invariant)]
public class MapChangePlugInSeason3 : MapChangePlugIn
{
    /// <summary>
    /// Initializes a new instance of the <see cref="MapChangePlugInSeason3"/> class.
    /// </summary>
    /// <param name="player">The player.</param>
    public MapChangePlugInSeason3(RemotePlayer player)
        : base(player)
    {
    }
}
