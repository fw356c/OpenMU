// <copyright file="CastleChestOpenRequestHandlerPlugIn.cs" company="MUnique">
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
/// Handles the request to open the castle chest at the senior NPC (custom extension).
/// </summary>
[PlugIn]
[Display(Name = nameof(PlugInResources.CastleChestOpenRequestHandlerPlugIn_Name), Description = nameof(PlugInResources.CastleChestOpenRequestHandlerPlugIn_Description), ResourceType = typeof(PlugInResources))]
[Guid("9A4C7E25-3B61-4D8F-A0E9-5F2B8C6D1E47")]
[BelongsToGroup(CastleHuntFeeGroupHandlerPlugIn.GroupKey)]
internal class CastleChestOpenRequestHandlerPlugIn : ISubPacketHandlerPlugIn
{
    private readonly CastleChestAction _action = new();

    /// <inheritdoc/>
    public bool IsEncryptionExpected => false;

    /// <inheritdoc/>
    public byte Key => CastleChestOpenRequest.SubCode;

    /// <inheritdoc/>
    public async ValueTask HandlePacketAsync(Player player, Memory<byte> packet)
    {
        if (packet.Length < CastleChestOpenRequest.Length)
        {
            return;
        }

        await this._action.OpenAsync(player, CastleSiegeHandlerContext.Get(player)).ConfigureAwait(false);
    }
}
