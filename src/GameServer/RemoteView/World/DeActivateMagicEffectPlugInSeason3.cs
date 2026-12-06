// <copyright file="DeActivateMagicEffectPlugInSeason3.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameServer.RemoteView.World;

using System.Runtime.InteropServices;
using MUnique.OpenMU.Network.PlugIns;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// The <see cref="DeActivateMagicEffectPlugIn"/> for clients of season 3 and later.
/// </summary>
/// <remarks>
/// The plugin with the highest minimum client version which is not above the version of the client is used.
/// Without this class, the season 2 variant of the magic effect would be used for season 6 clients, too.
/// </remarks>
[PlugIn]
[Display(Name = nameof(PlugInResources.DeActivateMagicEffectPlugInSeason3_Name), Description = nameof(PlugInResources.DeActivateMagicEffectPlugInSeason3_Description), ResourceType = typeof(PlugInResources))]
[Guid("FA9933F6-B6FB-4AD6-B583-6A5AF1AEE12B")]
[MinimumClient(3, 0, ClientLanguage.Invariant)]
public class DeActivateMagicEffectPlugInSeason3 : DeActivateMagicEffectPlugIn
{
    /// <summary>
    /// Initializes a new instance of the <see cref="DeActivateMagicEffectPlugInSeason3"/> class.
    /// </summary>
    /// <param name="player">The player.</param>
    public DeActivateMagicEffectPlugInSeason3(RemotePlayer player)
        : base(player)
    {
    }
}
