// <copyright file="JewelBankDepositRequestHandlerPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameServer.MessageHandler.JewelBank;

using System.Runtime.InteropServices;
using MUnique.OpenMU.GameLogic;
using MUnique.OpenMU.GameLogic.JewelBank;
using MUnique.OpenMU.Network.Packets.ClientToServer;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// Handler for the <see cref="JewelBankDepositRequest"/>: deposits jewels of the inventory.
/// </summary>
[PlugIn]
[Display(Name = nameof(PlugInResources.JewelBankDepositRequestHandlerPlugIn_Name), Description = nameof(PlugInResources.JewelBankDepositRequestHandlerPlugIn_Description), ResourceType = typeof(PlugInResources))]
[Guid("8B2F4E61-7C39-4D05-A1B8-3E6D9F2C5A74")]
[BelongsToGroup(JewelBankGroupHandler.GroupKey)]
internal class JewelBankDepositRequestHandlerPlugIn : ISubPacketHandlerPlugIn
{
    private readonly JewelBankAction _action = new();

    /// <inheritdoc/>
    public bool IsEncryptionExpected => false;

    /// <inheritdoc/>
    public byte Key => JewelBankDepositRequest.SubCode;

    /// <inheritdoc/>
    public async ValueTask HandlePacketAsync(Player player, Memory<byte> packet)
    {
        if (packet.Length < JewelBankDepositRequest.Length)
        {
            return;
        }

        JewelBankDepositRequest message = packet;
        await this._action.DepositAsync(player, message.JewelId, message.Count).ConfigureAwait(false);
    }
}
