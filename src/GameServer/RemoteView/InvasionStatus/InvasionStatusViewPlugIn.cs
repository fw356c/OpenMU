// <copyright file="InvasionStatusViewPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameServer.RemoteView.InvasionStatus;

using System.Runtime.InteropServices;
using MUnique.OpenMU.GameLogic.PlugIns.InvasionEvents;
using MUnique.OpenMU.GameLogic.Views;
using MUnique.OpenMU.Network;
using MUnique.OpenMU.Network.Packets.ServerToClient;
using MUnique.OpenMU.Network.PlugIns;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// The implementation of the <see cref="IInvasionStatusViewPlugIn"/> which sends the <see cref="InvasionStatus"/>
/// to the open source client, which has a window for the running invasions.
/// </summary>
[PlugIn]
[Display(Name = nameof(PlugInResources.InvasionStatusViewPlugIn_Name), Description = nameof(PlugInResources.InvasionStatusViewPlugIn_Description), ResourceType = typeof(PlugInResources))]
[Guid("6B2E9D41-5A73-4C18-9E06-D3A7F2B84C15")]
[MinimumClient(106, 3, ClientLanguage.Invariant)]
public class InvasionStatusViewPlugIn : IInvasionStatusViewPlugIn
{
    private readonly RemotePlayer _player;

    /// <summary>
    /// Initializes a new instance of the <see cref="InvasionStatusViewPlugIn"/> class.
    /// </summary>
    /// <param name="player">The player.</param>
    public InvasionStatusViewPlugIn(RemotePlayer player) => this._player = player;

    /// <inheritdoc />
    public async ValueTask ShowInvasionStatusAsync(IReadOnlyList<(string Invasion, InvasionMonsterCount Monsters)> monsters)
    {
        if (this._player.Connection is not { } connection)
        {
            return;
        }

        var count = Math.Min(monsters.Count, byte.MaxValue);
        int Write()
        {
            var size = InvasionStatusRef.GetRequiredSize(count);
            var packet = new InvasionStatusRef(connection.Output.GetSpan(size)[..size])
            {
                MonsterCount = (byte)count,
            };

            for (var i = 0; i < count; i++)
            {
                var (invasion, monster) = monsters[i];
                var entry = packet[i];
                entry.Invasion = invasion;
                entry.MapNumber = monster.MapNumber;
                entry.MonsterNumber = (ushort)monster.MonsterNumber;
                entry.Alive = (ushort)Math.Clamp(monster.Alive, 0, ushort.MaxValue);
                entry.Total = (ushort)Math.Clamp(monster.Total, 0, ushort.MaxValue);
            }

            return size;
        }

        await connection.SendAsync(Write).ConfigureAwait(false);
    }
}
