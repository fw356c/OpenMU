// <copyright file="TeleportPlugInSeason3.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameServer.RemoteView.World;

using System.Runtime.InteropServices;
using MUnique.OpenMU.Network.PlugIns;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// The <see cref="TeleportPlugIn"/> for clients of season 3 and later.
/// </summary>
/// <remarks>
/// The plugin with the highest minimum client version which is not above the version of the client is used.
/// Without this class, the season 2 variant of the teleport would be used for season 6 clients, too.
/// </remarks>
[PlugIn]
[Display(Name = nameof(PlugInResources.TeleportPlugInSeason3_Name), Description = nameof(PlugInResources.TeleportPlugInSeason3_Description), ResourceType = typeof(PlugInResources))]
[Guid("C4E0C59E-8894-46F8-9DC5-DA0D3E34C6EE")]
[MinimumClient(3, 0, ClientLanguage.Invariant)]
public class TeleportPlugInSeason3 : TeleportPlugIn
{
    /// <summary>
    /// Initializes a new instance of the <see cref="TeleportPlugInSeason3"/> class.
    /// </summary>
    /// <param name="player">The player.</param>
    public TeleportPlugInSeason3(RemotePlayer player)
        : base(player)
    {
    }
}
