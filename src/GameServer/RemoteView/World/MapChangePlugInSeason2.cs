// <copyright file="MapChangePlugInSeason2.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameServer.RemoteView.World;

using System.Runtime.InteropServices;
using MUnique.OpenMU.Network.PlugIns;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// The MapChange plugin for season 2 clients, which use the map change packet of version 0.75 (C3 1C) without a sub code.
/// </summary>
/// <remarks>
/// With the season 6 packet, the 1.02c client took the map change flag (1) as map number and always showed Dungeon.
/// </remarks>
[PlugIn]
[Display(Name = nameof(PlugInResources.MapChangePlugInSeason2_Name), Description = nameof(PlugInResources.MapChangePlugInSeason2_Description), ResourceType = typeof(PlugInResources))]
[Guid("D4E8A1C6-3B5F-4A27-9E0D-6C1F8B3A5E92")]
[MinimumClient(2, 0, ClientLanguage.Invariant)]
public class MapChangePlugInSeason2 : MapChangePlugIn075
{
    /// <summary>
    /// Initializes a new instance of the <see cref="MapChangePlugInSeason2"/> class.
    /// </summary>
    /// <param name="player">The player.</param>
    public MapChangePlugInSeason2(RemotePlayer player)
        : base(player)
    {
    }
}
