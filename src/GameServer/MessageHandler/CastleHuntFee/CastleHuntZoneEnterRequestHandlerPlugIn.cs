// <copyright file="CastleHuntZoneEnterRequestHandlerPlugIn.cs" company="MUnique">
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
/// Handles the request to enter the Land of Trials with the shown version of the entry fee (custom extension).
/// </summary>
[PlugIn]
[Display(Name = nameof(PlugInResources.CastleHuntZoneEnterRequestHandlerPlugIn_Name), Description = nameof(PlugInResources.CastleHuntZoneEnterRequestHandlerPlugIn_Description), ResourceType = typeof(PlugInResources))]
[Guid("2E8F6B14-9D73-4A2C-B5E1-0C4A7F3D9B28")]
[BelongsToGroup(CastleHuntFeeGroupHandlerPlugIn.GroupKey)]
internal class CastleHuntZoneEnterRequestHandlerPlugIn : ISubPacketHandlerPlugIn
{
    private readonly GameLogic.CastleSiege.Actions.CastleSiegeHuntZoneEnterAction _action = new();

    /// <inheritdoc/>
    public bool IsEncryptionExpected => false;

    /// <inheritdoc/>
    public byte Key => CastleHuntZoneEnterRequest.SubCode;

    /// <inheritdoc/>
    public async ValueTask HandlePacketAsync(Player player, Memory<byte> packet)
    {
        if (packet.Length < CastleHuntZoneEnterRequest.Length)
        {
            return;
        }

        CastleHuntZoneEnterRequest request = packet;
        var version = request.FeeVersion > int.MaxValue ? -1 : (int)request.FeeVersion;
        var result = await this._action.EnterAsync(player, CastleSiegeHandlerContext.Get(player), version).ConfigureAwait(false);
        await player.InvokeViewPlugInAsync<GameLogic.Views.CastleSiege.ICastleHuntFeeViewPlugIn>(view => view.ShowHuntZoneEnterResultAsync(result)).ConfigureAwait(false);
    }
}
