// <copyright file="TargetedSkillHandlerPlugInSeason2.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameServer.MessageHandler;

using System.Runtime.InteropServices;
using MUnique.OpenMU.GameLogic;
using MUnique.OpenMU.Network.Packets.ClientToServer;
using MUnique.OpenMU.Network.PlugIns;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// Handler for targeted skill packets of season 2 clients.
/// </summary>
/// <remarks>
/// The 1.02c client sends the 6 bytes of version 0.95, e.g. <c>C3 06 19 11 02 8A</c>, but the byte after the code
/// is the skill number (0x11 = energy ball), not the index in the skill list.
/// A packet with the length of the season 6 variant is handled like that.
/// </remarks>
[PlugIn]
[Display(Name = nameof(PlugInResources.TargetedSkillHandlerPlugInSeason2_Name), Description = nameof(PlugInResources.TargetedSkillHandlerPlugInSeason2_Description), ResourceType = typeof(PlugInResources))]
[Guid("6F1C8D3A-2B7E-4A59-9D04-8E5B1C7A3F62")]
[MinimumClient(2, 0, ClientLanguage.Invariant)]
internal class TargetedSkillHandlerPlugInSeason2 : TargetedSkillHandlerPlugIn
{
    /// <inheritdoc/>
    public override async ValueTask HandlePacketAsync(Player player, Memory<byte> packet)
    {
        if (packet.Length >= TargetedSkill.Length)
        {
            await base.HandlePacketAsync(player, packet).ConfigureAwait(false);
            return;
        }

        TargetedSkill095 message = packet;
        await this.HandleAsync(player, message.SkillIndex, message.TargetId).ConfigureAwait(false);
    }
}
