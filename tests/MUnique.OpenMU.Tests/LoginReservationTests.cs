// <copyright file="LoginReservationTests.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Tests;

using System.Threading;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.DataModel.Entities;
using MUnique.OpenMU.GameLogic;
using MUnique.OpenMU.GameLogic.Offline;
using MUnique.OpenMU.GameLogic.PlayerActions;
using MUnique.OpenMU.GameLogic.Views;
using MUnique.OpenMU.GameLogic.Views.Login;
using MUnique.OpenMU.GameServer;
using MUnique.OpenMU.Interfaces;
using MUnique.OpenMU.Persistence;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// OpenMU-BR: tests that a login reserves the account at the login server before it loads the
/// account, so that a quick reconnect can't load a copy which the old session is still saving over
/// (weavisel/Visel, 2026-10-15).
/// </summary>
[TestFixture]
public class LoginReservationTests
{
    private const string LoginName = "qa";

    private readonly List<string> _calls = new();

    private readonly List<GameServerContext> _contexts = new();

    private Mock<ILoginServer> _loginServer = null!;

    private Mock<IEventPublisher> _eventPublisher = null!;

    private Mock<IPlayerContext> _playerContext = null!;

    private Account? _account;

    /// <summary>
    /// Sets up the mocks of a fresh game server.
    /// </summary>
    [SetUp]
    public void SetUp()
    {
        this._calls.Clear();
        this._account = new Persistence.BasicModel.Account { LoginName = LoginName };
        this._loginServer = new Mock<ILoginServer>();
        this._eventPublisher = new Mock<IEventPublisher>();
        this._playerContext = new Mock<IPlayerContext> { DefaultValue = DefaultValue.Mock };
        this._playerContext
            .Setup(c => c.AuthenticateAsync(LoginName, It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(AccountState.Normal);
        this._playerContext
            .Setup(c => c.GetAccountByLoginNameAsync(LoginName, It.IsAny<CancellationToken>()))
            .Callback(() => this._calls.Add("load"))
            .ReturnsAsync(() => this._account);
    }

    /// <summary>
    /// Disposes the game server contexts of the test, which stops their timers.
    /// </summary>
    /// <returns>The task.</returns>
    [TearDown]
    public async Task TearDownAsync()
    {
        foreach (var context in this._contexts)
        {
            await context.DisposeAsync().ConfigureAwait(false);
        }

        this._contexts.Clear();
    }

    /// <summary>
    /// The account is reserved first and loaded afterwards.
    /// </summary>
    [Test]
    public async ValueTask ReservesTheAccountBeforeLoadingItAsync()
    {
        this.SetupReservation(true);
        var player = await this.CreatePlayerAtLoginScreenAsync().ConfigureAwait(false);

        await new LoginAction().LoginAsync(player, LoginName, "pw").ConfigureAwait(false);

        Assert.That(this._calls, Is.EqualTo(new[] { "reserve", "load" }));
        Assert.That(player.Account, Is.SameAs(this._account));
        this.VerifyLoginResult(player, LoginResult.Ok);
        this._loginServer.Verify(l => l.LogOffAsync(It.IsAny<string>(), It.IsAny<byte>()), Times.Never);
    }

    /// <summary>
    /// The account may have an offline session on another game server. It ends after the account was reserved,
    /// and before it's loaded, so that there are never two diverging copies of the account in the game.
    /// </summary>
    [Test]
    public async ValueTask EndsOfflineSessionOfOtherServersBeforeLoadingAsync()
    {
        this.SetupReservation(true);
        this._eventPublisher
            .Setup(e => e.AccountLoggedInAsync(It.IsAny<byte>(), LoginName))
            .Callback(() => this._calls.Add("end offline session"));
        var player = await this.CreatePlayerAtLoginScreenAsync().ConfigureAwait(false);

        await new LoginAction().LoginAsync(player, LoginName, "pw").ConfigureAwait(false);

        Assert.That(this._calls, Is.EqualTo(new[] { "reserve", "end offline session", "load" }));
    }

    /// <summary>
    /// A login on another game server stops the offline session, a login on the same one is handled by the login itself.
    /// </summary>
    /// <param name="serverId">The server of the login; the offline session runs on server 1.</param>
    /// <param name="isActive">Whether the offline session is still active afterwards.</param>
    [TestCase(1, true)]
    [TestCase(2, false)]
    public async ValueTask LoginOnOtherServerStopsOfflineSessionAsync(byte serverId, bool isActive)
    {
        await using var gameServer = TestGameServers.Create(new Persistence.BasicModel.GameConfiguration());
        var manager = gameServer.Context.OfflinePlayerManager;
        Assert.That(manager.TryAdd(LoginName, new OfflinePlayer(gameServer.Context)), Is.True);

        await gameServer.AccountLoggedInAsync(serverId, LoginName).ConfigureAwait(false);

        Assert.That(manager.IsActive(LoginName), Is.EqualTo(isActive));
    }

    /// <summary>
    /// An offline session which is about to start is stopped after it started, and not in between.
    /// </summary>
    [Test]
    public async ValueTask StopWaitsForTheStartOfTheOfflineSessionAsync()
    {
        await using var gameServer = TestGameServers.Create(new Persistence.BasicModel.GameConfiguration());
        var manager = gameServer.Context.OfflinePlayerManager;
        var starting = new TaskCompletionSource();
        manager.TryAdd(LoginName, new OfflinePlayer(gameServer.Context) { Starting = starting.Task });

        var stopping = manager.StopAsync(LoginName).AsTask();
        Assert.That(stopping.IsCompleted, Is.False);
        starting.SetResult();
        await stopping.WaitAsync(TimeSpan.FromSeconds(10)).ConfigureAwait(false);

        Assert.That(manager.IsActive(LoginName), Is.False);
    }

    /// <summary>
    /// The account is logged off after the player disconnected and saved its progress, and not before.
    /// </summary>
    [Test]
    public async ValueTask OfflineSessionStartLogsOffAfterSavingAsync()
    {
        var player = await this.CreatePlayerAtLoginScreenAsync().ConfigureAwait(false);
        await PlayerTestHelper.EnterWorldAsync(player, PlayerTestHelper.CreateCharacter(player.GameContext)).ConfigureAwait(false);
        player.SelectedCharacter!.Name = "qa1";
        player.SetLoginServerRegistration(LoginName);
        State? stateAtLogOff = null;
        this._loginServer
            .Setup(l => l.LogOffAsync(LoginName, It.IsAny<byte>()))
            .Callback(() => stateAtLogOff = player.PlayerState.CurrentState);

        await player.GameContext.OfflinePlayerManager.StartAsync(player, LoginName, context => new OfflinePlayer(context), false).ConfigureAwait(false);

        this._loginServer.Verify(l => l.LogOffAsync(LoginName, It.IsAny<byte>()), Times.Once);
        Assert.That(stateAtLogOff, Is.EqualTo(PlayerState.Finished));
    }

    /// <summary>
    /// An account which is still reserved by another session is refused, and the reservation of
    /// the other session is left alone.
    /// </summary>
    [Test]
    public async ValueTask RefusesAnAccountWhichIsStillReservedAsync()
    {
        this.SetupReservation(false);
        var player = await this.CreatePlayerAtLoginScreenAsync().ConfigureAwait(false);

        await new LoginAction().LoginAsync(player, LoginName, "pw").ConfigureAwait(false);

        Assert.That(player.Account, Is.Not.SameAs(this._account));
        this.VerifyLoginResult(player, LoginResult.AccountAlreadyConnected);
        this._eventPublisher.Verify(e => e.PlayerAlreadyLoggedInAsync(It.IsAny<byte>(), LoginName), Times.Once);
        this._loginServer.Verify(l => l.LogOffAsync(It.IsAny<string>(), It.IsAny<byte>()), Times.Never);
    }

    /// <summary>
    /// When the game server ends the lost session of the account, the same login succeeds. The account is loaded
    /// only afterwards, so with everything the old session saved.
    /// </summary>
    [Test]
    public async ValueTask GetsTheAccountOfALostSessionAsync()
    {
        var oldSessionEnded = false;
        this._loginServer
            .Setup(l => l.TryLoginAsync(LoginName, It.IsAny<byte>()))
            .Callback(() => this._calls.Add("reserve"))
            .ReturnsAsync(() => oldSessionEnded);
        this._eventPublisher
            .Setup(e => e.PlayerAlreadyLoggedInAsync(It.IsAny<byte>(), LoginName))
            .Callback(() =>
            {
                this._calls.Add("end lost session");
                oldSessionEnded = true;
            });
        var player = await this.CreatePlayerAtLoginScreenAsync().ConfigureAwait(false);

        await new LoginAction().LoginAsync(player, LoginName, "pw").ConfigureAwait(false);

        Assert.That(this._calls, Is.EqualTo(new[] { "reserve", "end lost session", "reserve", "load" }));
        this.VerifyLoginResult(player, LoginResult.Ok);
    }

    /// <summary>
    /// A template account may be logged in several times, so it neither needs nor keeps a reservation.
    /// </summary>
    /// <param name="reserved">Whether the login server granted the reservation.</param>
    [TestCase(true)]
    [TestCase(false)]
    public async ValueTask TemplateAccountDoesNotKeepTheReservationAsync(bool reserved)
    {
        this._account!.IsTemplate = true;
        this.SetupReservation(reserved);
        var player = await this.CreatePlayerAtLoginScreenAsync().ConfigureAwait(false);

        await new LoginAction().LoginAsync(player, LoginName, "pw").ConfigureAwait(false);

        Assert.That(player.Account, Is.SameAs(this._account));
        this.VerifyLoginResult(player, LoginResult.Ok);
        this._loginServer.Verify(l => l.LogOffAsync(LoginName, It.IsAny<byte>()), reserved ? Times.Once() : Times.Never());
    }

    /// <summary>
    /// When the account can't be loaded after it was reserved, the reservation is released again.
    /// </summary>
    [Test]
    public async ValueTask ReleasesTheReservationWhenTheAccountCanNotBeLoadedAsync()
    {
        this._account = null;
        this.SetupReservation(true);
        var player = await this.CreatePlayerAtLoginScreenAsync().ConfigureAwait(false);

        await new LoginAction().LoginAsync(player, LoginName, "pw").ConfigureAwait(false);

        this.VerifyLoginResult(player, LoginResult.ConnectionError);
        this._loginServer.Verify(l => l.LogOffAsync(LoginName, It.IsAny<byte>()), Times.Once);
    }

    /// <summary>
    /// A session which gave up its account doesn't save anymore.
    /// </summary>
    private void SetupReservation(bool result)
    {
        this._loginServer
            .Setup(l => l.TryLoginAsync(LoginName, It.IsAny<byte>()))
            .Callback(() => this._calls.Add("reserve"))
            .ReturnsAsync(result);
    }

    private void VerifyLoginResult(Player player, LoginResult result)
    {
        Mock.Get(player.ViewPlugIns.GetPlugIn<IShowLoginResultPlugIn>()!)
            .Verify(p => p.ShowLoginResultAsync(result), Times.Once);
    }

    private async ValueTask<Player> CreatePlayerAtLoginScreenAsync()
    {
        var gameServer = LoginTestSetup.CreateGameServerContext(LoginTestSetup.CreatePersistence(this._playerContext.Object), this._loginServer.Object, this._eventPublisher.Object);
        this._contexts.Add(gameServer);
        var player = new LoginTestPlayer(gameServer);
        await player.PlayerState.TryAdvanceToAsync(PlayerState.LoginScreen).ConfigureAwait(false);
        return player;
    }
}
