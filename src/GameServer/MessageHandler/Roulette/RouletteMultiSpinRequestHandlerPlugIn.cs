// <copyright file="RouletteMultiSpinRequestHandlerPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameServer.MessageHandler.Roulette;

using System.Runtime.InteropServices;
using MUnique.OpenMU.GameLogic;
using MUnique.OpenMU.GameLogic.Roulette;
using MUnique.OpenMU.Network.Packets.ClientToServer;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// Handles the request to spin the roulette several times at once, e.g. ten times.
/// </summary>
[PlugIn]
[Display(Name = nameof(PlugInResources.RouletteMultiSpinRequestHandlerPlugIn_Name), Description = nameof(PlugInResources.RouletteMultiSpinRequestHandlerPlugIn_Description), ResourceType = typeof(PlugInResources))]
[Guid("9B4C2E71-5D83-4F0A-A6E1-3D8F5B0C2E64")]
[BelongsToGroup(RouletteGroupHandler.GroupKey)]
internal class RouletteMultiSpinRequestHandlerPlugIn : ISubPacketHandlerPlugIn
{
    private readonly RouletteAction _action = new();

    /// <inheritdoc/>
    public bool IsEncryptionExpected => false;

    /// <inheritdoc/>
    public byte Key => RouletteMultiSpinRequest.SubCode;

    /// <inheritdoc/>
    public async ValueTask HandlePacketAsync(Player player, Memory<byte> packet)
    {
        if (packet.Length < RouletteMultiSpinRequest.Length)
        {
            return;
        }

        RouletteMultiSpinRequest request = packet;
        await this._action.SpinManyAsync(player, request.Count).ConfigureAwait(false);
    }
}
