// <copyright file="AreaSkillAttackHandlerPlugInSeason2.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameServer.MessageHandler;

using System.Runtime.InteropServices;
using MUnique.OpenMU.GameLogic;
using MUnique.OpenMU.GameLogic.PlayerActions.Skills;
using MUnique.OpenMU.Network.Packets.ClientToServer;
using MUnique.OpenMU.Network.PlugIns;
using MUnique.OpenMU.Pathfinding;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// Handler for area skill packets of season 2 clients.
/// </summary>
/// <remarks>
/// Like their targeted skill packets, the area skill packets of 1.02c clients are expected to have the layout of
/// version 0.95 with the skill number instead of the index in the skill list.
/// A packet with the length of the season 6 variant is handled like that.
/// </remarks>
[PlugIn]
[Display(Name = nameof(PlugInResources.AreaSkillAttackHandlerPlugInSeason2_Name), Description = nameof(PlugInResources.AreaSkillAttackHandlerPlugInSeason2_Description), ResourceType = typeof(PlugInResources))]
[Guid("A2D7E4F9-1C3B-4E86-B5A0-7F9C2E6D1B48")]
[MinimumClient(2, 0, ClientLanguage.Invariant)]
internal class AreaSkillAttackHandlerPlugInSeason2 : IPacketHandlerPlugIn
{
    private readonly AreaSkillAttackHandlerPlugIn _season6Handler = new();
    private readonly AreaSkillAttackAction _attackAction = new();

    /// <inheritdoc/>
    public bool IsEncryptionExpected => true;

    /// <inheritdoc/>
    public byte Key => AreaSkill.Code;

    /// <inheritdoc/>
    public async ValueTask HandlePacketAsync(Player player, Memory<byte> packet)
    {
        if (packet.Length >= AreaSkill.Length)
        {
            await this._season6Handler.HandlePacketAsync(player, packet).ConfigureAwait(false);
            return;
        }

        AreaSkill095 message = packet;
        if (player.SkillList is null || !player.SkillList.ContainsSkill(message.SkillIndex))
        {
            return;
        }

        await this._attackAction.AttackAsync(player, 0, message.SkillIndex, new Point(message.TargetX, message.TargetY), message.Rotation).ConfigureAwait(false);
    }
}
