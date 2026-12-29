// <copyright file="RemotePlayerLostConnectionTest.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Tests;

using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.GameLogic;
using MUnique.OpenMU.GameServer;
using MUnique.OpenMU.GameServer.RemoteView;
using MUnique.OpenMU.Network;
using MUnique.OpenMU.Network.PlugIns;
using MUnique.OpenMU.Persistence;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// Tests for <see cref="RemotePlayer.IsConnectionLostAsync"/>.
/// </summary>
[TestFixture]
public class RemotePlayerLostConnectionTest
{
    private static readonly TimeSpan Timeout = TimeSpan.FromMilliseconds(200);

    /// <summary>
    /// A connection is lost only when sent data isn't acknowledged in time. A quiet connection without such data isn't.
    /// </summary>
    /// <param name="hasUnacknowledgedData">Whether sent data waits for its acknowledgment.</param>
    /// <returns>Whether the connection is lost.</returns>
    [TestCase(true, ExpectedResult = true)]
    [TestCase(false, ExpectedResult = false)]
    public async Task<bool> SilentClientAsync(bool hasUnacknowledgedData)
    {
        return await IsLostAsync(() => new TransportState(TimeSpan.FromMinutes(1), hasUnacknowledgedData)).ConfigureAwait(false);
    }

    /// <summary>
    /// A client which acknowledges something during the check is reachable, no matter what else is on its way.
    /// </summary>
    [Test]
    public async Task AnsweringClientIsNotLostAsync()
    {
        var checks = 0;
        var isLost = await IsLostAsync(() => new TransportState(++checks < 3 ? TimeSpan.FromMinutes(1) : TimeSpan.Zero, true)).ConfigureAwait(false);

        Assert.That(isLost, Is.False);
        Assert.That(checks, Is.EqualTo(3));
    }

    /// <summary>
    /// Nothing is assumed when the state is unknown.
    /// </summary>
    [Test]
    public async Task UnknownStateIsNotLostAsync()
    {
        Assert.That(await IsLostAsync(() => null).ConfigureAwait(false), Is.False);
    }

    private static async ValueTask<bool> IsLostAsync(Func<TransportState?> state)
    {
        var gameContext = new Mock<IGameServerContext>();
        gameContext.Setup(c => c.PersistenceContextProvider)
            .Returns(new Mock<IPersistenceContextProvider> { DefaultValue = DefaultValue.Mock }.Object);
        gameContext.Setup(c => c.Configuration).Returns(new GameConfiguration());
        gameContext.Setup(c => c.PlugInManager).Returns(new PlugInManager(null, NullLoggerFactory.Instance, null, null));
        gameContext.Setup(c => c.LoggerFactory).Returns(NullLoggerFactory.Instance);
        var connection = new Mock<IConnection>();
        connection.Setup(c => c.Connected).Returns(true);
        connection.Setup(c => c.TransportState).Returns(state);
        await using var player = new RemotePlayer(gameContext.Object, connection.Object, new ClientVersion(6, 3, ClientLanguage.English));
        return await player.IsConnectionLostAsync(Timeout).ConfigureAwait(false);
    }
}
