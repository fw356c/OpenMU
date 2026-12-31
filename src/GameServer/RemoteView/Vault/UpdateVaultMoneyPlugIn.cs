// <copyright file="UpdateVaultMoneyPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameServer.RemoteView.Vault;

using System.Runtime.InteropServices;
using MUnique.OpenMU.GameLogic.Views.Vault;
using MUnique.OpenMU.Network.Packets.ServerToClient;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// The default implementation of the <see cref="IUpdateVaultMoneyPlugIn"/> which is forwarding everything to the game client with specific data packets.
/// </summary>
[PlugIn]
[Display(Name = nameof(PlugInResources.UpdateVaultMoneyPlugIn_Name), Description = nameof(PlugInResources.UpdateVaultMoneyPlugIn_Description), ResourceType = typeof(PlugInResources))]
[Guid("78b0567d-4976-4861-bea2-9561ea166199")]
public class UpdateVaultMoneyPlugIn : IUpdateVaultMoneyPlugIn
{
    private readonly RemotePlayer _player;

    /// <summary>
    /// Initializes a new instance of the <see cref="UpdateVaultMoneyPlugIn"/> class.
    /// </summary>
    /// <param name="player">The player.</param>
    public UpdateVaultMoneyPlugIn(RemotePlayer player) => this._player = player;

    /// <inheritdoc/>
    public async ValueTask UpdateVaultMoneyAsync(bool success)
    {
        // Each page of the vault keeps its own zen, so it's the one of the opened page.
        var vault = this._player.Vault?.ItemStorage ?? this._player.Account!.Vault!;
        await this._player.Connection.SendVaultMoneyUpdateAsync(
            success,
            success ? (uint)vault.Money : 0,
            success ? (uint)this._player.Money : 0)
            .ConfigureAwait(false);
    }
}