// <copyright file="TeleportPlugInSeason2.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameServer.RemoteView.World;

using System.Runtime.InteropServices;
using MUnique.OpenMU.Network.PlugIns;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// The Teleport plugin for season 2 clients, which use the map change packet of version 0.75 (C3 1C) without a sub code.
/// </summary>
/// <remarks>
/// With the season 6 packet, the 1.02c client took the map change flag (1) as map number and always showed Dungeon.
/// </remarks>
[PlugIn]
[Display(Name = nameof(PlugInResources.TeleportPlugInSeason2_Name), Description = nameof(PlugInResources.TeleportPlugInSeason2_Description), ResourceType = typeof(PlugInResources))]
[Guid("E7B2C9D4-6A1E-4F38-8C5B-2D9F4A7E1B63")]
[MinimumClient(2, 0, ClientLanguage.Invariant)]
public class TeleportPlugInSeason2 : TeleportPlugIn075
{
    /// <summary>
    /// Initializes a new instance of the <see cref="TeleportPlugInSeason2"/> class.
    /// </summary>
    /// <param name="player">The player.</param>
    public TeleportPlugInSeason2(RemotePlayer player)
        : base(player)
    {
    }
}
