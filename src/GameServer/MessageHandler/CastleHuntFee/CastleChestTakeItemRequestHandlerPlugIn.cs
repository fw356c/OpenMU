// <copyright file="CastleChestTakeItemRequestHandlerPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameServer.MessageHandler.CastleHuntFee;

using System.Runtime.InteropServices;
using MUnique.OpenMU.GameLogic;
using MUnique.OpenMU.GameLogic.CastleSiege.HuntFee;
using MUnique.OpenMU.GameServer.MessageHandler.CastleSiege;
using MUnique.OpenMU.Network.Packets.ClientToServer;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// Handles the request to take an item out of the castle chest (custom extension).
/// </summary>
[PlugIn]
[Display(Name = nameof(PlugInResources.CastleChestTakeItemRequestHandlerPlugIn_Name), Description = nameof(PlugInResources.CastleChestTakeItemRequestHandlerPlugIn_Description), ResourceType = typeof(PlugInResources))]
[Guid("C62D1F83-7E45-4B9A-8D06-1A3E9F5C7B24")]
[BelongsToGroup(CastleHuntFeeGroupHandlerPlugIn.GroupKey)]
internal class CastleChestTakeItemRequestHandlerPlugIn : ISubPacketHandlerPlugIn
{
    private readonly CastleChestAction _action = new();

    /// <inheritdoc/>
    public bool IsEncryptionExpected => false;

    /// <inheritdoc/>
    public byte Key => CastleChestTakeItemRequest.SubCode;

    /// <inheritdoc/>
    public async ValueTask HandlePacketAsync(Player player, Memory<byte> packet)
    {
        if (packet.Length < CastleChestTakeItemRequest.Length)
        {
            return;
        }

        CastleChestTakeItemRequest request = packet;
        await this._action.TakeItemAsync(player, CastleSiegeHandlerContext.Get(player), request.Slot).ConfigureAwait(false);
    }
}
