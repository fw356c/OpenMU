// <copyright file="ShowVaultPagesPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameServer.RemoteView.Vault;

using System.Runtime.InteropServices;
using MUnique.OpenMU.GameLogic.Views.Vault;
using MUnique.OpenMU.Network.Packets.ServerToClient;
using MUnique.OpenMU.Network.PlugIns;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// The default implementation of the <see cref="IShowVaultPagesPlugIn"/> which is forwarding everything to the game client with specific data packets.
/// </summary>
[PlugIn]
[Display(Name = nameof(PlugInResources.ShowVaultPagesPlugIn_Name), Description = nameof(PlugInResources.ShowVaultPagesPlugIn_Description), ResourceType = typeof(PlugInResources))]
[Guid("9C3E7B15-2D84-4A6F-B0E1-5F8A4C2D7E63")]
[MinimumClient(106, 3, ClientLanguage.Invariant)]
public class ShowVaultPagesPlugIn : IShowVaultPagesPlugIn
{
    private readonly RemotePlayer _player;

    /// <summary>
    /// Initializes a new instance of the <see cref="ShowVaultPagesPlugIn"/> class.
    /// </summary>
    /// <param name="player">The player.</param>
    public ShowVaultPagesPlugIn(RemotePlayer player) => this._player = player;

    /// <inheritdoc/>
    public async ValueTask ShowVaultPagesAsync(byte page, byte pageCount, byte usablePageCount)
    {
        await this._player.Connection.SendVaultPageInformationAsync(page, pageCount, usablePageCount).ConfigureAwait(false);
    }
}
