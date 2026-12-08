// <copyright file="JewelBankOpenRequestHandlerPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameServer.MessageHandler.JewelBank;

using System.Runtime.InteropServices;
using MUnique.OpenMU.GameLogic;
using MUnique.OpenMU.GameLogic.JewelBank;
using MUnique.OpenMU.Network.Packets.ClientToServer;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// Handler for the <see cref="JewelBankOpenRequest"/>: shows the jewel bank.
/// </summary>
[PlugIn]
[Display(Name = nameof(PlugInResources.JewelBankOpenRequestHandlerPlugIn_Name), Description = nameof(PlugInResources.JewelBankOpenRequestHandlerPlugIn_Description), ResourceType = typeof(PlugInResources))]
[Guid("5E1B7C94-2D63-4A8F-B05E-9C4F1A7D3B28")]
[BelongsToGroup(JewelBankGroupHandler.GroupKey)]
internal class JewelBankOpenRequestHandlerPlugIn : ISubPacketHandlerPlugIn
{
    private readonly JewelBankAction _action = new();

    /// <inheritdoc/>
    public bool IsEncryptionExpected => false;

    /// <inheritdoc/>
    public byte Key => JewelBankOpenRequest.SubCode;

    /// <inheritdoc/>
    public async ValueTask HandlePacketAsync(Player player, Memory<byte> packet)
    {
        if (packet.Length < JewelBankOpenRequest.Length)
        {
            return;
        }

        await this._action.OpenAsync(player).ConfigureAwait(false);
    }
}
