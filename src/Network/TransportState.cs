// <copyright file="TransportState.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Network;

using System.Net.Sockets;

/// <summary>
/// How the other side of a connection answers on the transport level.
/// </summary>
/// <param name="SinceLastAcknowledgment">The time since the other side acknowledged something the last time.</param>
/// <param name="HasUnacknowledgedData">If set to <c>true</c>, sent data waits for its acknowledgment.</param>
public readonly record struct TransportState(TimeSpan SinceLastAcknowledgment, bool HasUnacknowledgedData)
{
    // The option and the offsets of the struct tcp_info of the linux kernel (include/uapi/linux/tcp.h).
    private const int TcpProtocolLevel = 6;
    private const int TcpInfoOption = 11;
    private const int UnacknowledgedOffset = 24;
    private const int LastAcknowledgmentOffset = 56;
    private const int RequiredLength = 60;

    /// <summary>
    /// Reads the state of a TCP socket.
    /// </summary>
    /// <param name="socket">The socket.</param>
    /// <returns>The state, or <c>null</c>, if the operating system doesn't tell it or the socket is closed.</returns>
    public static TransportState? Read(Socket socket)
    {
        if (!OperatingSystem.IsLinux())
        {
            return null;
        }

        Span<byte> info = stackalloc byte[RequiredLength];
        try
        {
            if (socket.GetRawSocketOption(TcpProtocolLevel, TcpInfoOption, info) < RequiredLength)
            {
                return null;
            }
        }
        catch (Exception ex) when (ex is SocketException or ObjectDisposedException)
        {
            return null;
        }

        return new TransportState(
            TimeSpan.FromMilliseconds(ReadUInt32(info[LastAcknowledgmentOffset..])),
            ReadUInt32(info[UnacknowledgedOffset..]) > 0);
    }

    // The kernel writes the struct in the byte order of the machine.
    private static uint ReadUInt32(ReadOnlySpan<byte> source) => BitConverter.ToUInt32(source);
}
