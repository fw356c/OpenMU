// <copyright file="VaultPageChangeRequestHandlerPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameServer.MessageHandler.VaultPages;

using System.Runtime.InteropServices;
using MUnique.OpenMU.GameLogic;
using MUnique.OpenMU.GameLogic.VaultPages;
using MUnique.OpenMU.Network.Packets.ClientToServer;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// Handles the request to switch the page of the opened vault.
/// </summary>
[PlugIn]
[Display(Name = nameof(PlugInResources.VaultPageChangeRequestHandlerPlugIn_Name), Description = nameof(PlugInResources.VaultPageChangeRequestHandlerPlugIn_Description), ResourceType = typeof(PlugInResources))]
[Guid("D07B5E28-4A61-4F93-B2C8-1E9F6A3D5C74")]
[BelongsToGroup(VaultPagesGroupHandler.GroupKey)]
internal class VaultPageChangeRequestHandlerPlugIn : ISubPacketHandlerPlugIn
{
    /// <inheritdoc/>
    public bool IsEncryptionExpected => false;

    /// <inheritdoc/>
    public byte Key => VaultPageChangeRequest.SubCode;

    /// <inheritdoc/>
    public async ValueTask HandlePacketAsync(Player player, Memory<byte> packet)
    {
        if (packet.Length < VaultPageChangeRequest.Length)
        {
            return;
        }

        VaultPageChangeRequest request = packet;
        await VaultPagesAction.SwitchPageAsync(player, request.Page).ConfigureAwait(false);
    }
}
