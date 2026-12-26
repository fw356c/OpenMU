// <copyright file="CastleChestTakeCoinsRequestHandlerPlugIn.cs" company="MUnique">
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
/// Handles the request to take coins out of the coin vault of the castle (custom extension).
/// </summary>
[PlugIn]
[Display(Name = nameof(PlugInResources.CastleChestTakeCoinsRequestHandlerPlugIn_Name), Description = nameof(PlugInResources.CastleChestTakeCoinsRequestHandlerPlugIn_Description), ResourceType = typeof(PlugInResources))]
[Guid("5F3B9D72-1C84-4E6A-B7F0-8D2A4C6E9B15")]
[BelongsToGroup(CastleHuntFeeGroupHandlerPlugIn.GroupKey)]
internal class CastleChestTakeCoinsRequestHandlerPlugIn : ISubPacketHandlerPlugIn
{
    private readonly CastleChestAction _action = new();

    /// <inheritdoc/>
    public bool IsEncryptionExpected => false;

    /// <inheritdoc/>
    public byte Key => CastleChestTakeCoinsRequest.SubCode;

    /// <inheritdoc/>
    public async ValueTask HandlePacketAsync(Player player, Memory<byte> packet)
    {
        if (packet.Length < CastleChestTakeCoinsRequest.Length)
        {
            return;
        }

        CastleChestTakeCoinsRequest request = packet;
        await this._action.TakeCoinsAsync(player, CastleSiegeHandlerContext.Get(player), (CastleHuntFeeCoinType)request.CoinType, request.Amount).ConfigureAwait(false);
    }
}
