// <copyright file="CastleHuntFeeRemoteViewTests.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Tests;

using System.Buffers.Binary;
using Microsoft.Extensions.Logging.Abstractions;
using MUnique.OpenMU.GameLogic.CastleSiege.HuntFee;
using MUnique.OpenMU.GameLogic.Views;
using MUnique.OpenMU.GameServer.RemoteView;
using MUnique.OpenMU.GameServer.RemoteView.CastleSiege;
using MUnique.OpenMU.Network.PlugIns;
using MUnique.OpenMU.PlugIns;
using BasicModel = MUnique.OpenMU.Persistence.BasicModel;

/// <summary>
/// Tests the packets of the entry fee of the Land of Trials and the castle chest, which the open source client parses
/// at fixed offsets.
/// </summary>
[TestFixture]
public class CastleHuntFeeRemoteViewTests
{
    /// <summary>
    /// Tests the offsets of the information about the fee.
    /// </summary>
    [Test]
    public async ValueTask HuntFeeInformationHasTheOffsetsOfTheClientAsync()
    {
        var (player, output) = PlayerTestHelper.CreateRemotePlayer();
        var configuration = new CastleHuntFeeConfiguration { IsWCoinPAllowed = false };
        var fee = new CastleHuntFee(1000, 5, 0, 7, [new(14, 13, 0, 2), new(12, 15, 0, 3)]);
        await new CastleHuntFeeViewPlugIn(player)
            .ShowHuntFeeInfoAsync(new CastleHuntFeeInfo(true, false, true, 42, fee, configuration))
            .ConfigureAwait(false);

        var data = output.ToArray();
        Assert.Multiple(() =>
        {
            Assert.That(data[0], Is.EqualTo(0xC2));
            Assert.That(BinaryPrimitives.ReadUInt16BigEndian(data.AsSpan(1)), Is.EqualTo(data.Length));
            Assert.That(data.Length, Is.EqualTo(67 + (5 * configuration.AllowedItems.Count)));
            Assert.That(data[3], Is.EqualTo(0xF4));
            Assert.That(data[4], Is.EqualTo(0x01));
            Assert.That(data[5], Is.EqualTo(1), "owner guild master");
            Assert.That(data[6], Is.EqualTo(0), "exempt");
            Assert.That(data[7], Is.EqualTo(1), "open to others");
            Assert.That(BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(8)), Is.EqualTo(42));
            Assert.That(data[12], Is.EqualTo(0b1011), "coin mask without WCoin (P)");
            Assert.That(BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(13)), Is.EqualTo(1000));
            Assert.That(BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(17)), Is.EqualTo(5));
            Assert.That(BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(25)), Is.EqualTo(7));
            Assert.That(BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(29)), Is.EqualTo(configuration.MaximumZen));
            Assert.That(BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(37)), Is.Zero, "maximum WCoin (P) of a coin which isn't allowed");
            Assert.That(data[45], Is.EqualTo(2));
            Assert.That(data.AsSpan(46, 10).ToArray(), Is.EqualTo(new byte[] { 14, 13, 0, 0, 2, 12, 15, 0, 0, 3 }));
            Assert.That(data.AsSpan(56, 10).ToArray(), Is.All.Zero);
            Assert.That(data[66], Is.EqualTo(configuration.AllowedItems.Count));
            Assert.That(data.AsSpan(67, 5).ToArray(), Is.EqualTo(new byte[] { 14, 13, 0, 0, 10 }));
        });
    }

    /// <summary>
    /// Tests the header and the coins of the content of the castle chest.
    /// </summary>
    [Test]
    public async ValueTask CastleChestContentsHasTheOffsetsOfTheClientAsync()
    {
        var manager = new PlugInManager(null, NullLoggerFactory.Instance, null, null);
        manager.RegisterPlugIn<IViewPlugIn, ItemSerializerExtended>();
        var (player, output) = PlayerTestHelper.CreateRemotePlayer(manager, new ClientVersion(106, 3, ClientLanguage.Invariant));
        var item = new BasicModel.Item
        {
            Definition = new BasicModel.ItemDefinition { Group = 14, Number = 13, Width = 1, Height = 1, Durability = 1 },
            Durability = 1,
            ItemSlot = 5,
        };
        await new CastleHuntFeeViewPlugIn(player).ShowCastleChestAsync(true, 10, 20, long.MaxValue, [item]).ConfigureAwait(false);

        var data = output.ToArray();
        Assert.Multiple(() =>
        {
            Assert.That(data[0], Is.EqualTo(0xC2));
            Assert.That(BinaryPrimitives.ReadUInt16BigEndian(data.AsSpan(1)), Is.EqualTo(data.Length));
            Assert.That(data[3], Is.EqualTo(0xF4));
            Assert.That(data[4], Is.EqualTo(0x10));
            Assert.That(data[5], Is.EqualTo(1));
            Assert.That(BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(6)), Is.EqualTo(10));
            Assert.That(BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(10)), Is.EqualTo(20));
            Assert.That(BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(14)), Is.EqualTo(uint.MaxValue));
            Assert.That(BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(18)), Is.EqualTo(1));
            Assert.That(BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(20)), Is.EqualTo(5), "slot");
            Assert.That(data[22], Is.EqualTo(data.Length - 23), "item length");
            Assert.That(data[23] >> 4, Is.EqualTo(14), "group of the item");
        });
    }
}
