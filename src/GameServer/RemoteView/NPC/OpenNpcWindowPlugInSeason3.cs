// <copyright file="OpenNpcWindowPlugInSeason3.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameServer.RemoteView.NPC;

using System.Runtime.InteropServices;
using MUnique.OpenMU.Network.PlugIns;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// The <see cref="OpenNpcWindowPlugIn"/> for clients of season 3 and later.
/// </summary>
/// <remarks>
/// The plugin with the highest minimum client version which is not above the version of the client is used.
/// Without this class, the season 2 variant of the NPC window would be used for season 6 clients, too.
/// </remarks>
[PlugIn]
[Display(Name = nameof(PlugInResources.OpenNpcWindowPlugInSeason3_Name), Description = nameof(PlugInResources.OpenNpcWindowPlugInSeason3_Description), ResourceType = typeof(PlugInResources))]
[Guid("A781D78E-1D3E-48B3-A155-B355BD8786FD")]
[MinimumClient(3, 0, ClientLanguage.Invariant)]
public class OpenNpcWindowPlugInSeason3 : OpenNpcWindowPlugIn
{
    /// <summary>
    /// Initializes a new instance of the <see cref="OpenNpcWindowPlugInSeason3"/> class.
    /// </summary>
    /// <param name="player">The player.</param>
    public OpenNpcWindowPlugInSeason3(RemotePlayer player)
        : base(player)
    {
    }
}
