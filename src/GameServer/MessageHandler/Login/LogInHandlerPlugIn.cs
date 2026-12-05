// <copyright file="LogInHandlerPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameServer.MessageHandler.Login;

using System.Runtime.InteropServices;
using Microsoft.Extensions.Logging;
using MUnique.OpenMU.GameLogic;
using MUnique.OpenMU.GameLogic.PlayerActions;
using MUnique.OpenMU.GameServer.RemoteView;
using MUnique.OpenMU.Network;
using MUnique.OpenMU.Network.Packets;
using MUnique.OpenMU.Network.Packets.ClientToServer;
using MUnique.OpenMU.Network.PlugIns;
using MUnique.OpenMU.Network.Xor;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// Packet handler for login packets.
/// </summary>
[PlugIn]
[Display(Name = nameof(PlugInResources.LogInHandlerPlugIn_Name), Description = nameof(PlugInResources.LogInHandlerPlugIn_Description), ResourceType = typeof(PlugInResources))]
[Guid("4A816FE5-809B-4D42-AF9F-1929FABD3295")]
[BelongsToGroup(LogInOutGroup.GroupKey)]
public class LogInHandlerPlugIn : ISubPacketHandlerPlugIn
{
    private readonly ISpanDecryptor _decryptor = new Xor3Decryptor(0);

    private readonly LoginAction _loginAction = new();

    /// <inheritdoc/>
    public bool IsEncryptionExpected => true;

    /// <inheritdoc/>
    public byte Key => LoginLongPassword.SubCode;

    /// <inheritdoc/>
    public async ValueTask HandlePacketAsync(Player player, Memory<byte> packet)
    {
        if (packet.Length < 42)
        {
            if (packet.Length > 28 + 3)
            {
                LoginShortPassword message = packet;
                await this.HandleLoginAsync(player, this.Decrypt(message.Username), this.Decrypt(message.Password), message.TickCount, ResolveVersion(player, message.ClientVersion, packet.Length)).ConfigureAwait(false);
            }
            else
            {
                // we have some version like 0.75 which just uses three bytes as version identifier
                Login075 message = packet;
                await this.HandleLoginAsync(player, this.Decrypt(message.Username), this.Decrypt(message.Password), message.TickCount, ResolveVersion(player, message.ClientVersion, packet.Length)).ConfigureAwait(false);
            }
        }
        else if (packet.Length < LoginLongPassword.Length)
        {
            // Clients like 1.02c (season 2) send the short password variant with a length of 50 bytes.
            // Reading it as the long variant would take the version from the middle of the serial.
            LoginShortPassword message = packet;
            await this.HandleLoginAsync(player, this.Decrypt(message.Username), this.Decrypt(message.Password), message.TickCount, ResolveVersion(player, message.ClientVersion, packet.Length)).ConfigureAwait(false);
        }
        else
        {
            LoginLongPassword message = packet;
            await this.HandleLoginAsync(player, this.Decrypt(message.Username), this.Decrypt(message.Password), message.TickCount, ResolveVersion(player, message.ClientVersion, packet.Length)).ConfigureAwait(false);
        }
    }

    private static ClientVersion ResolveVersion(Player player, Span<byte> versionBytes, int packetLength)
    {
        var version = ClientVersionResolver.Resolve(versionBytes);
        if (!ClientVersionResolver.IsKnown(versionBytes))
        {
            player.Logger.LogWarning("The client sent the unknown version {VersionBytes} in a login packet of {PacketLength} bytes, so it's handled as {Version}. To support it, enter these bytes as version of its game client definition.", Convert.ToHexString(versionBytes), packetLength, version);
        }

        return version;
    }

    private string Decrypt(Span<byte> stringSpan)
    {
        this._decryptor.Decrypt(stringSpan);
        return stringSpan.ExtractString(0, stringSpan.Length, Encoding.UTF8);
    }

    private async ValueTask HandleLoginAsync(Player player, string username, string password, uint tickCount, ClientVersion version)
    {
        if (player.Logger.IsEnabled(LogLevel.Debug))
        {
            player.Logger.LogDebug($"User tries to log in. username:{username}, version:{version}, tickCount:{tickCount} ");
        }

        await this._loginAction.LoginAsync(player, username, password).ConfigureAwait(false);
        if (player is RemotePlayer remotePlayer)
        {
            // Set Version in RemotePlayer so that the right plugins will be selected
            remotePlayer.ClientVersion = version;
        }
    }
}