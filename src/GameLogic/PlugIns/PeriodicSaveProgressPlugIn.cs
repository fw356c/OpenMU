// <copyright file="PeriodicSaveProgressPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlugIns;

using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using MUnique.OpenMU.GameLogic.Offline;
using MUnique.OpenMU.GameLogic.PlugIns.PeriodicTasks;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// Saves the progress of players periodically when their status is 'EnteredWorld'.
/// </summary>
[PlugIn]
[Display(Name = nameof(PlugInResources.PeriodicSaveProgressPlugIn_Name), Description = nameof(PlugInResources.PeriodicSaveProgressPlugIn_Description), ResourceType = typeof(PlugInResources))]
[Guid("CEBBD5BD-B0DF-4768-816D-AF8DF78888B2")]
public class PeriodicSaveProgressPlugIn : IPeriodicTaskPlugIn, ISupportCustomConfiguration<PeriodicSaveProgressPlugInConfiguration>, ISupportDefaultCustomConfiguration
{
    /// <summary>
    /// The number of failed saves in a row, after which the player is warned. A single one may have a passing reason,
    /// like a short interruption of the database.
    /// </summary>
    private const int FailedSavesUntilWarning = 3;

    /// <summary>
    /// The number of failed saves in a row of each player.
    /// </summary>
    private readonly ConditionalWeakTable<Player, StrongBox<int>> _failedSaves = new();

    /// <summary>
    /// The time of the next save, for each game server: the plugin instance is shared by the game servers of a process.
    /// </summary>
    private readonly PerServerSchedule _schedule = new();

    /// <inheritdoc />
    public PeriodicSaveProgressPlugInConfiguration? Configuration { get; set; }

    /// <inheritdoc />
    public async ValueTask ExecuteTaskAsync(GameContext gameContext)
    {
        var configuration = this.Configuration ??= CreateDefaultConfiguration();
        if (!this._schedule.TryStartRun(gameContext, configuration.Interval))
        {
            return;
        }

        var logger = gameContext.LoggerFactory.CreateLogger(this.GetType().Name);
        using var scope = logger.BeginScope(gameContext);
        logger.LogDebug("Starting periodical save...");
        try
        {
            var players = await gameContext.GetPlayersAsync().ConfigureAwait(false);
            foreach (var player in players)
            {
                using var loggerScope = player.Logger.BeginScope(
                    ("Account", player.Account?.LoginName ?? string.Empty),
                    ("Character", player.SelectedCharacter?.Name ?? string.Empty));
                try
                {
                    if (player.PlayerState.CurrentState == PlayerState.EnteredWorld)
                    {
                        await player.SaveProgressAsync().ConfigureAwait(false);
                        this._failedSaves.Remove(player);
                    }
                    else
                    {
                        player.Logger.LogDebug("Skipping saving the progress periodically for player '{player}' because the state is {state}", player, player.PlayerState.CurrentState);
                    }
                }
                catch (Exception ex)
                {
                    player.Logger.LogError(ex, "Error when saving the progress periodically for player '{player}': {ex}", player, ex);
                    await this.OnSaveFailedAsync(player).ConfigureAwait(false);
                }
            }

            logger.LogDebug("Finished periodical save without errors.");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Unexpected error when saving player data periodically.");
        }
    }

    /// <inheritdoc />
    public void ForceStart()
    {
        this._schedule.ForceStart();
    }

    /// <inheritdoc />
    public object CreateDefaultConfig()
    {
        return CreateDefaultConfiguration();
    }

    /// <summary>
    /// Counts a failed save of the player. After some in a row, it warns the player, and ends an offline session,
    /// because nobody sees the warning there and the character would go on for hours without being saved.
    /// </summary>
    /// <param name="player">The player.</param>
    internal async ValueTask OnSaveFailedAsync(Player player)
    {
        if (++this._failedSaves.GetOrCreateValue(player).Value < FailedSavesUntilWarning)
        {
            return;
        }

        try
        {
            if (player is not OfflinePlayer)
            {
                await player.ShowLocalizedBlueMessageAsync(nameof(PlayerMessage.ProgressNotSaved)).ConfigureAwait(false);
            }
            else if (player.Account is { IsBot: false, LoginName: { } loginName })
            {
                player.Logger.LogError("Ending the offline session of {LoginName}, because its progress can't be saved.", loginName);
                await player.GameContext.OfflinePlayerManager.StopAsync(loginName).ConfigureAwait(false);
            }
        }
        catch (Exception ex)
        {
            player.Logger.LogError(ex, "Error when handling the failed saves of player {Player}.", player);
        }
    }

    private static PeriodicSaveProgressPlugInConfiguration CreateDefaultConfiguration()
    {
        return new PeriodicSaveProgressPlugInConfiguration();
    }
}