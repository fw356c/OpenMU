// <copyright file="CastleHuntFeeSetRequestHandlerPlugIn.cs" company="MUnique">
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
/// Handles the request of the guild master of the castle owner to set the entry fee of the Land of Trials (custom extension).
/// </summary>
[PlugIn]
[Display(Name = nameof(PlugInResources.CastleHuntFeeSetRequestHandlerPlugIn_Name), Description = nameof(PlugInResources.CastleHuntFeeSetRequestHandlerPlugIn_Description), ResourceType = typeof(PlugInResources))]
[Guid("7D19C4E3-2A86-4B07-9F35-6E8B1D4A2C93")]
[BelongsToGroup(CastleHuntFeeGroupHandlerPlugIn.GroupKey)]
internal class CastleHuntFeeSetRequestHandlerPlugIn : ISubPacketHandlerPlugIn
{
    private readonly CastleHuntFeeAction _action = new();

    /// <inheritdoc/>
    public bool IsEncryptionExpected => false;

    /// <inheritdoc/>
    public byte Key => CastleHuntFeeSetRequest.SubCode;

    /// <inheritdoc/>
    public async ValueTask HandlePacketAsync(Player player, Memory<byte> packet)
    {
        if (packet.Length < CastleHuntFeeSetRequest.GetRequiredSize(0))
        {
            return;
        }

        CastleHuntFeeSetRequest request = packet;
        var itemCount = Math.Min((int)request.ItemCount, CastleHuntFeeConfiguration.MaximumFeeItemEntries + 1);
        if (packet.Length < CastleHuntFeeSetRequest.GetRequiredSize(itemCount))
        {
            return;
        }

        var items = new List<GameLogic.CastleSiege.HuntFee.CastleHuntFeeItem>(itemCount);
        for (var i = 0; i < itemCount; i++)
        {
            var item = request[i];
            items.Add(new(item.ItemGroup, (short)item.ItemNumber, item.ItemLevel, item.Quantity));
        }

        var fee = new CastleHuntFee(ToInt(request.Zen), ToInt(request.WCoinC), ToInt(request.WCoinP), ToInt(request.GoblinPoints), items);
        await this._action.SetAsync(player, CastleSiegeHandlerContext.Get(player), fee, request.OpenToOthers).ConfigureAwait(false);
    }

    /// <summary>
    /// Converts an amount of the packet; an amount above the integer range is invalid in any case.
    /// </summary>
    private static int ToInt(uint value) => value > int.MaxValue ? -1 : (int)value;
}
