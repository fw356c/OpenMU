// <copyright file="AreaSkillAttackHandlerPlugInSeason3.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameServer.MessageHandler;

using System.Runtime.InteropServices;
using MUnique.OpenMU.Network.PlugIns;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// The <see cref="AreaSkillAttackHandlerPlugIn"/> for clients of season 3 and later.
/// </summary>
/// <remarks>
/// The plugin with the highest minimum client version which is not above the version of the client is used.
/// Without this class, the season 2 variant would be used for season 6 clients, too, and their area skills
/// would only be handled correctly as long as the packet length tells the two layouts apart.
/// </remarks>
[PlugIn]
[Display(Name = nameof(PlugInResources.AreaSkillAttackHandlerPlugInSeason3_Name), Description = nameof(PlugInResources.AreaSkillAttackHandlerPlugInSeason3_Description), ResourceType = typeof(PlugInResources))]
[Guid("5B8E2C41-9D7A-4F36-A1E8-3C6D0F4B7A92")]
[MinimumClient(3, 0, ClientLanguage.Invariant)]
internal class AreaSkillAttackHandlerPlugInSeason3 : AreaSkillAttackHandlerPlugIn
{
}
