// <copyright file="RouletteOpenRequestHandlerPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameServer.MessageHandler.Roulette;

using System.Runtime.InteropServices;
using MUnique.OpenMU.GameLogic;
using MUnique.OpenMU.GameLogic.Roulette;
using MUnique.OpenMU.Network.Packets.ClientToServer;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// Handles the request to open the roulette.
/// </summary>
[PlugIn]
[Display(Name = nameof(PlugInResources.RouletteOpenRequestHandlerPlugIn_Name), Description = nameof(PlugInResources.RouletteOpenRequestHandlerPlugIn_Description), ResourceType = typeof(PlugInResources))]
[Guid("2A7F9C41-8E53-4B06-9D2C-5F1E7A3B6C84")]
[BelongsToGroup(RouletteGroupHandler.GroupKey)]
internal class RouletteOpenRequestHandlerPlugIn : ISubPacketHandlerPlugIn
{
    private readonly RouletteAction _action = new();

    /// <inheritdoc/>
    public bool IsEncryptionExpected => false;

    /// <inheritdoc/>
    public byte Key => RouletteOpenRequest.SubCode;

    /// <inheritdoc/>
    public async ValueTask HandlePacketAsync(Player player, Memory<byte> packet)
    {
        if (packet.Length < RouletteOpenRequest.Length)
        {
            return;
        }

        await this._action.OpenAsync(player).ConfigureAwait(false);
    }
}
