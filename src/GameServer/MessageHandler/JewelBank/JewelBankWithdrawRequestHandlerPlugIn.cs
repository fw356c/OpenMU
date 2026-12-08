// <copyright file="JewelBankWithdrawRequestHandlerPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameServer.MessageHandler.JewelBank;

using System.Runtime.InteropServices;
using MUnique.OpenMU.GameLogic;
using MUnique.OpenMU.GameLogic.JewelBank;
using MUnique.OpenMU.Network.Packets.ClientToServer;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// Handler for the <see cref="JewelBankWithdrawRequest"/>: withdraws jewels into the inventory.
/// </summary>
[PlugIn]
[Display(Name = nameof(PlugInResources.JewelBankWithdrawRequestHandlerPlugIn_Name), Description = nameof(PlugInResources.JewelBankWithdrawRequestHandlerPlugIn_Description), ResourceType = typeof(PlugInResources))]
[Guid("D74A1C3E-9B58-4F26-8E0D-5A2B7C4F9E13")]
[BelongsToGroup(JewelBankGroupHandler.GroupKey)]
internal class JewelBankWithdrawRequestHandlerPlugIn : ISubPacketHandlerPlugIn
{
    private readonly JewelBankAction _action = new();

    /// <inheritdoc/>
    public bool IsEncryptionExpected => false;

    /// <inheritdoc/>
    public byte Key => JewelBankWithdrawRequest.SubCode;

    /// <inheritdoc/>
    public async ValueTask HandlePacketAsync(Player player, Memory<byte> packet)
    {
        if (packet.Length < JewelBankWithdrawRequest.Length)
        {
            return;
        }

        JewelBankWithdrawRequest message = packet;
        await this._action.WithdrawAsync(player, message.JewelId, message.Count, message.AsPacks).ConfigureAwait(false);
    }
}
