// <copyright file="RouletteViewPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameServer.RemoteView.Roulette;

using System.Runtime.InteropServices;
using MUnique.OpenMU.GameLogic.Roulette;
using MUnique.OpenMU.GameLogic.Views;
using MUnique.OpenMU.Network;
using MUnique.OpenMU.Network.Packets.ServerToClient;
using MUnique.OpenMU.Network.PlugIns;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// The implementation of the <see cref="IRouletteViewPlugIn"/> which sends the <see cref="RouletteInformation"/> and the
/// <see cref="RouletteResult"/> and <see cref="RouletteMultiSpinResult"/> to the open source client, which has a window for the roulette.
/// </summary>
[PlugIn]
[Display(Name = nameof(PlugInResources.RouletteViewPlugIn_Name), Description = nameof(PlugInResources.RouletteViewPlugIn_Description), ResourceType = typeof(PlugInResources))]
[Guid("C5A93E27-1F64-4D8B-9E07-4B2D8F6C3A91")]
[MinimumClient(106, 3, ClientLanguage.Invariant)]
public class RouletteViewPlugIn : IRouletteViewPlugIn
{
    private readonly RemotePlayer _player;

    /// <summary>
    /// Initializes a new instance of the <see cref="RouletteViewPlugIn"/> class.
    /// </summary>
    /// <param name="player">The player.</param>
    public RouletteViewPlugIn(RemotePlayer player) => this._player = player;

    /// <inheritdoc />
    public async ValueTask ShowRouletteAsync(RouletteConfiguration configuration, int balance)
    {
        if (this._player.Connection is not { } connection)
        {
            return;
        }

        var prizes = configuration.Prizes;
        var count = Math.Min(prizes.Count, byte.MaxValue);
        int Write()
        {
            var size = RouletteInformationRef.GetRequiredSize(count);
            var packet = new RouletteInformationRef(connection.Output.GetSpan(size)[..size])
            {
                Currency = (byte)configuration.Currency,
                CoinGroup = configuration.CoinGroup,
                CoinNumber = (ushort)configuration.CoinNumber,
                CoinLevel = configuration.CoinLevel,
                Price = (uint)Math.Max(configuration.Price, 0),
                Balance = (uint)Math.Max(balance, 0),
                PrizeCount = (byte)count,
            };

            for (var i = 0; i < count; i++)
            {
                var prize = prizes[i];
                var entry = packet[i];
                entry.ItemGroup = prize.ItemGroup;
                entry.ItemNumber = (ushort)prize.ItemNumber;
                entry.ItemLevel = prize.ItemLevel;
                entry.Count = Math.Max(prize.Count, (byte)1);
                entry.Rarity = (byte)prize.Rarity;
            }

            return size;
        }

        await connection.SendAsync(Write).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async ValueTask ShowSpinResultAsync(RouletteSpinResult result, int prizeIndex, int balance)
    {
        await this._player.Connection.SendRouletteResultAsync((byte)result, (byte)Math.Clamp(prizeIndex, 0, byte.MaxValue), (uint)Math.Max(balance, 0)).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async ValueTask ShowMultiSpinResultAsync(RouletteSpinResult result, IReadOnlyList<int> prizeIndexes, int balance)
    {
        if (this._player.Connection is not { } connection)
        {
            return;
        }

        var count = Math.Min(prizeIndexes.Count, byte.MaxValue);
        int Write()
        {
            var size = RouletteMultiSpinResultRef.GetRequiredSize(count);
            var packet = new RouletteMultiSpinResultRef(connection.Output.GetSpan(size)[..size])
            {
                Result = (byte)result,
                Balance = (uint)Math.Max(balance, 0),
                PrizeCount = (byte)count,
            };

            for (var i = 0; i < count; i++)
            {
                var entry = packet[i];
                entry.PrizeIndex = (byte)Math.Clamp(prizeIndexes[i], 0, byte.MaxValue);
            }

            return size;
        }

        await connection.SendAsync(Write).ConfigureAwait(false);
    }
}
