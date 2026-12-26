// <copyright file="CastleHuntFeeViewPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameServer.RemoteView.CastleSiege;

using System.Buffers.Binary;
using System.Runtime.InteropServices;
using MUnique.OpenMU.DataModel.Entities;
using MUnique.OpenMU.GameLogic.CastleSiege.HuntFee;
using MUnique.OpenMU.GameLogic.Views.CastleSiege;
using MUnique.OpenMU.Network;
using MUnique.OpenMU.Network.Packets.ServerToClient;
using MUnique.OpenMU.Network.PlugIns;
using MUnique.OpenMU.PlugIns;
using CastleChestResult = MUnique.OpenMU.GameLogic.CastleSiege.HuntFee.CastleChestResult;
using CastleHuntFeeSetResult = MUnique.OpenMU.GameLogic.CastleSiege.HuntFee.CastleHuntFeeSetResult;
using CastleHuntZoneEnterResult = MUnique.OpenMU.GameLogic.CastleSiege.HuntFee.CastleHuntZoneEnterResult;

/// <summary>
/// The implementation of the <see cref="ICastleHuntFeeViewPlugIn"/> for the open source client, which has windows for the
/// entry fee of the Land of Trials and the castle chest.
/// </summary>
[PlugIn]
[Display(Name = nameof(PlugInResources.CastleHuntFeeViewPlugIn_Name), Description = nameof(PlugInResources.CastleHuntFeeViewPlugIn_Description), ResourceType = typeof(PlugInResources))]
[Guid("3C8E5A17-9B42-4F6D-8A13-D7E2B4F6C985")]
[MinimumClient(106, 3, ClientLanguage.Invariant)]
public class CastleHuntFeeViewPlugIn : ICastleHuntFeeViewPlugIn
{
    private const int FeeItemEntryLength = 5;

    private readonly RemotePlayer _player;

    /// <summary>
    /// Initializes a new instance of the <see cref="CastleHuntFeeViewPlugIn"/> class.
    /// </summary>
    /// <param name="player">The player.</param>
    public CastleHuntFeeViewPlugIn(RemotePlayer player) => this._player = player;

    /// <inheritdoc />
    public async ValueTask ShowHuntFeeInfoAsync(CastleHuntFeeInfo info)
    {
        if (this._player.Connection is not { } connection)
        {
            return;
        }

        var configuration = info.Configuration;
        var allowedItems = configuration.AllowedItems.Take(byte.MaxValue).ToList();
        var feeItems = info.Fee.Items.Take(CastleHuntFeeConfiguration.MaximumFeeItemEntries).ToList();
        int Write()
        {
            var size = CastleHuntFeeInformationRef.GetRequiredSize(allowedItems.Count);
            var span = connection.Output.GetSpan(size)[..size];
            span.Clear(); // the pipe's memory is reused, and booleans only set their bit
            span.Clear();
            var packet = new CastleHuntFeeInformationRef(span)
            {
                IsOwnerGuildMaster = info.IsOwnerGuildMaster,
                IsExempt = info.IsExempt,
                OpenToOthers = info.IsOpenToOthers,
                FeeVersion = (uint)Math.Max(info.FeeVersion, 0),
                EnabledCoinMask = GetCoinMask(configuration),
                Zen = (uint)Math.Max(info.Fee.Zen, 0),
                WCoinC = (uint)Math.Max(info.Fee.WCoinC, 0),
                WCoinP = (uint)Math.Max(info.Fee.WCoinP, 0),
                GoblinPoints = (uint)Math.Max(info.Fee.GoblinPoints, 0),
                MaximumZen = (uint)configuration.GetMaximum(CastleHuntFeeCoinType.Zen),
                MaximumWCoinC = (uint)configuration.GetMaximum(CastleHuntFeeCoinType.WCoinC),
                MaximumWCoinP = (uint)configuration.GetMaximum(CastleHuntFeeCoinType.WCoinP),
                MaximumGoblinPoints = (uint)configuration.GetMaximum(CastleHuntFeeCoinType.GoblinPoints),
                FeeItemCount = (byte)feeItems.Count,
                AllowedItemCount = (byte)allowedItems.Count,
            };

            var feeItemData = packet.FeeItems;
            for (var i = 0; i < feeItems.Count; i++)
            {
                var entry = feeItemData.Slice(i * FeeItemEntryLength, FeeItemEntryLength);
                entry[0] = feeItems[i].ItemGroup;
                BinaryPrimitives.WriteUInt16LittleEndian(entry[1..], (ushort)feeItems[i].ItemNumber);
                entry[3] = feeItems[i].ItemLevel;
                entry[4] = feeItems[i].Quantity;
            }

            for (var i = 0; i < allowedItems.Count; i++)
            {
                var entry = packet[i];
                entry.ItemGroup = allowedItems[i].ItemGroup;
                entry.ItemNumber = (ushort)allowedItems[i].ItemNumber;
                entry.ItemLevel = allowedItems[i].ItemLevel;
                entry.MaximumQuantity = allowedItems[i].MaximumQuantity;
            }

            return size;
        }

        await connection.SendAsync(Write).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async ValueTask ShowHuntFeeSetResultAsync(CastleHuntFeeSetResult result)
    {
        await this._player.Connection.SendCastleHuntFeeSetResultAsync((byte)result).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async ValueTask ShowHuntZoneEnterResultAsync(CastleHuntZoneEnterResult result)
    {
        await this._player.Connection.SendCastleHuntZoneEnterResultAsync((byte)result).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async ValueTask ShowCastleChestAsync(bool isOwnerGuildMaster, long wcoinC, long wcoinP, long goblinPoints, IReadOnlyCollection<Item> items)
    {
        if (this._player.Connection is not { } connection)
        {
            return;
        }

        var validItems = items.Where(item => item.Definition is not null).Take(ushort.MaxValue).ToList();
        int Write()
        {
            var itemSerializer = this._player.ItemSerializer;
            var maximumEntryLength = CastleChestContentsRef.CastleChestItemRef.GetRequiredSize(itemSerializer.NeededSpace);
            var maximumSize = CastleChestContentsRef.GetRequiredSize(validItems.Count, maximumEntryLength);
            var span = connection.Output.GetSpan(maximumSize)[..maximumSize];
            span.Clear(); // the pipe's memory is reused, and booleans only set their bit
            var packet = new CastleChestContentsRef(span)
            {
                IsOwnerGuildMaster = isOwnerGuildMaster,
                WCoinC = ToUInt(wcoinC),
                WCoinP = ToUInt(wcoinP),
                GoblinPoints = ToUInt(goblinPoints),
                ItemCount = (ushort)validItems.Count,
            };

            var actualSize = CastleChestContentsRef.GetRequiredSize(0, 0);
            foreach (var item in validItems)
            {
                var entry = new CastleChestContentsRef.CastleChestItemRef(span[actualSize..]);
                entry.Slot = item.ItemSlot;
                var itemLength = itemSerializer.SerializeItem(entry.ItemData, item);
                entry.ItemLength = (byte)itemLength;
                actualSize += CastleChestContentsRef.CastleChestItemRef.GetRequiredSize(itemLength);
            }

            span[..actualSize].SetPacketSize();
            return actualSize;
        }

        await connection.SendAsync(Write).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async ValueTask ShowCastleChestResultAsync(CastleChestResult result)
    {
        await this._player.Connection.SendCastleChestResultAsync((byte)result).ConfigureAwait(false);
    }

    private static byte GetCoinMask(CastleHuntFeeConfiguration configuration)
    {
        var mask = 0;
        foreach (var coinType in Enum.GetValues<CastleHuntFeeCoinType>())
        {
            if (configuration.IsAllowed(coinType))
            {
                mask |= 1 << (int)coinType;
            }
        }

        return (byte)mask;
    }

    private static uint ToUInt(long value) => (uint)Math.Clamp(value, 0, uint.MaxValue);
}
