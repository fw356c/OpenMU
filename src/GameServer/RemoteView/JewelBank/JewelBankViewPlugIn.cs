// <copyright file="JewelBankViewPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameServer.RemoteView.JewelBank;

using System.Runtime.InteropServices;
using MUnique.OpenMU.GameLogic.JewelBank;
using MUnique.OpenMU.GameLogic.Views;
using MUnique.OpenMU.Network;
using MUnique.OpenMU.Network.Packets.ServerToClient;
using MUnique.OpenMU.Network.PlugIns;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// The implementation of the <see cref="IJewelBankViewPlugIn"/> which sends the balances with the <see cref="JewelBankBalances"/>
/// to the open source client, which has a window for the jewel bank.
/// </summary>
[PlugIn]
[Display(Name = nameof(PlugInResources.JewelBankViewPlugIn_Name), Description = nameof(PlugInResources.JewelBankViewPlugIn_Description), ResourceType = typeof(PlugInResources))]
[Guid("F2A86D3B-1E47-4C95-B830-6D9E2F4A7C15")]
[MinimumClient(106, 3, ClientLanguage.Invariant)]
public class JewelBankViewPlugIn : IJewelBankViewPlugIn
{
    private readonly RemotePlayer _player;

    /// <summary>
    /// Initializes a new instance of the <see cref="JewelBankViewPlugIn"/> class.
    /// </summary>
    /// <param name="player">The player.</param>
    public JewelBankViewPlugIn(RemotePlayer player) => this._player = player;

    /// <inheritdoc />
    public async ValueTask ShowBalancesAsync(IReadOnlyList<(JewelBankJewel Jewel, int Amount)> balances)
    {
        if (this._player.Connection is not { } connection)
        {
            return;
        }

        var count = Math.Min(balances.Count, byte.MaxValue);
        int Write()
        {
            var size = JewelBankBalancesRef.GetRequiredSize(count);
            var packet = new JewelBankBalancesRef(connection.Output.GetSpan(size)[..size])
            {
                JewelCount = (byte)count,
            };

            for (var i = 0; i < count; i++)
            {
                var (jewel, amount) = balances[i];
                var entry = packet[i];
                entry.JewelId = (byte)i;
                entry.ItemGroup = jewel.ItemGroup;
                entry.ItemNumber = (ushort)jewel.ItemNumber;
                entry.Amount = (uint)Math.Max(amount, 0);
                entry.HasPack = jewel.PackGroup is not null && jewel.PackNumber is not null;
                entry.ItemLevel = jewel.ItemLevel;
            }

            return size;
        }

        await connection.SendAsync(Write).ConfigureAwait(false);
    }
}
