// <copyright file="InvasionStatusRequestHandlerPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameServer.MessageHandler.InvasionStatus;

using System.Runtime.InteropServices;
using MUnique.OpenMU.GameLogic;
using MUnique.OpenMU.GameLogic.PlugIns.InvasionEvents;
using MUnique.OpenMU.Network.Packets.ClientToServer;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// Handles the request for the status of the running invasions.
/// </summary>
[PlugIn]
[Display(Name = nameof(PlugInResources.InvasionStatusRequestHandlerPlugIn_Name), Description = nameof(PlugInResources.InvasionStatusRequestHandlerPlugIn_Description), ResourceType = typeof(PlugInResources))]
[Guid("A84D1F37-2C65-4E9B-B7D0-6E3F8A1C5B29")]
[BelongsToGroup(InvasionStatusGroupHandler.GroupKey)]
internal class InvasionStatusRequestHandlerPlugIn : ISubPacketHandlerPlugIn
{
    private readonly InvasionStatusAction _action = new();

    /// <inheritdoc/>
    public bool IsEncryptionExpected => false;

    /// <inheritdoc/>
    public byte Key => InvasionStatusRequest.SubCode;

    /// <inheritdoc/>
    public async ValueTask HandlePacketAsync(Player player, Memory<byte> packet)
    {
        if (packet.Length < InvasionStatusRequest.Length)
        {
            return;
        }

        await this._action.ShowAsync(player).ConfigureAwait(false);
    }
}
