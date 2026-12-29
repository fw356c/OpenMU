// <copyright file="TransportStateTest.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Network.Tests;

using System.Net;
using System.Net.Sockets;

/// <summary>
/// Tests for <see cref="TransportState"/>.
/// </summary>
[TestFixture]
[Platform("Linux")]
public class TransportStateTest
{
    /// <summary>
    /// A reachable peer acknowledges sent data, even when its application doesn't read it.
    /// </summary>
    [Test]
    public async Task ReachablePeerAcknowledgesUnreadDataAsync()
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        using var client = new TcpClient();
        await client.ConnectAsync((IPEndPoint)listener.LocalEndpoint).ConfigureAwait(false);
        using var server = await listener.AcceptSocketAsync().ConfigureAwait(false);
        await Task.Delay(300).ConfigureAwait(false);
        var before = TransportState.Read(server);

        await server.SendAsync(new byte[] { 1, 2, 3 }).ConfigureAwait(false);
        await Task.Delay(100).ConfigureAwait(false);
        var after = TransportState.Read(server);

        Assert.That(before!.Value.SinceLastAcknowledgment, Is.GreaterThan(TimeSpan.FromMilliseconds(200)));
        Assert.That(after!.Value.SinceLastAcknowledgment, Is.LessThan(before.Value.SinceLastAcknowledgment));
        Assert.That(after.Value.HasUnacknowledgedData, Is.False);
    }

    /// <summary>
    /// The state of a closed socket is unknown.
    /// </summary>
    [Test]
    public void ClosedSocketIsUnknown()
    {
        var socket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
        socket.Dispose();

        Assert.That(TransportState.Read(socket), Is.Null);
    }
}
