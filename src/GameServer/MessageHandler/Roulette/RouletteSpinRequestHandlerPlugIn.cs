// <copyright file="RouletteSpinRequestHandlerPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameServer.MessageHandler.Roulette;

using System.Runtime.InteropServices;
using MUnique.OpenMU.GameLogic;
using MUnique.OpenMU.GameLogic.Roulette;
using MUnique.OpenMU.Network.Packets.ClientToServer;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// Handles the request to spin the roulette.
/// </summary>
[PlugIn]
[Display(Name = nameof(PlugInResources.RouletteSpinRequestHandlerPlugIn_Name), Description = nameof(PlugInResources.RouletteSpinRequestHandlerPlugIn_Description), ResourceType = typeof(PlugInResources))]
[Guid("6D3E1B85-4A72-4C9F-B8E0-2C7F4A9D1E53")]
[BelongsToGroup(RouletteGroupHandler.GroupKey)]
internal class RouletteSpinRequestHandlerPlugIn : ISubPacketHandlerPlugIn
{
    private readonly RouletteAction _action = new();

    /// <inheritdoc/>
    public bool IsEncryptionExpected => false;

    /// <inheritdoc/>
    public byte Key => RouletteSpinRequest.SubCode;

    /// <inheritdoc/>
    public async ValueTask HandlePacketAsync(Player player, Memory<byte> packet)
    {
        if (packet.Length < RouletteSpinRequest.Length)
        {
            return;
        }

        await this._action.SpinAsync(player).ConfigureAwait(false);
    }
}
