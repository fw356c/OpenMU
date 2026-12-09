// <copyright file="OfflineStorePlayer.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.Offline;

using System.Threading;

/// <summary>
/// An offline player which only keeps the personal store of its character open, without hunting, e.g. after /offstore.
/// The session ends after the configured duration, when the store closes, or when the account logs in again.
/// </summary>
public class OfflineStorePlayer : OfflinePlayer
{
    private static readonly TimeSpan CheckInterval = TimeSpan.FromSeconds(30);

    private readonly string _loginName;

    private readonly TimeSpan _duration;

    private readonly CancellationTokenSource _cancellation = new();

    /// <summary>
    /// Initializes a new instance of the <see cref="OfflineStorePlayer"/> class.
    /// </summary>
    /// <param name="gameContext">The game context.</param>
    /// <param name="loginName">The login name of the account.</param>
    /// <param name="duration">The duration after which the store closes.</param>
    public OfflineStorePlayer(IGameContext gameContext, string loginName, TimeSpan duration)
        : base(gameContext)
    {
        this._loginName = loginName;
        this._duration = duration;
    }

    /// <inheritdoc />
    protected override void StartIntelligence()
    {
        _ = this.WatchStoreAsync(this._cancellation.Token);
    }

    /// <inheritdoc />
    protected override async ValueTask DisposeAsyncCore()
    {
        await this._cancellation.CancelAsync().ConfigureAwait(false);
        this._cancellation.Dispose();
        await base.DisposeAsyncCore().ConfigureAwait(false);
    }

    private async Task WatchStoreAsync(CancellationToken cancellationToken)
    {
        try
        {
            var end = DateTime.UtcNow + this._duration;
            while (!cancellationToken.IsCancellationRequested
                   && DateTime.UtcNow < end
                   && this.ShopStorage?.StoreOpen is true)
            {
                await Task.Delay(CheckInterval, cancellationToken).ConfigureAwait(false);
            }

            if (!cancellationToken.IsCancellationRequested)
            {
                await this.GameContext.OfflinePlayerManager.StopAsync(this._loginName).ConfigureAwait(false);
            }
        }
        catch (OperationCanceledException)
        {
            // The session ended otherwise, e.g. by a login.
        }
        catch (Exception ex)
        {
            this.Logger.LogError(ex, "Error in the offline store of {loginName}.", this._loginName);
        }
    }
}
