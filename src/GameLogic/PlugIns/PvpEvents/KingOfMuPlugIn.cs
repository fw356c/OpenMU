// <copyright file="KingOfMuPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlugIns.PvpEvents;

using System.Runtime.InteropServices;
using MUnique.OpenMU.GameLogic.PlugIns.PeriodicTasks;
using MUnique.OpenMU.GameLogic.Rewards;
using MUnique.OpenMU.Interfaces;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// The king of MU: during the event, a member of a guild takes the throne with /rei at its place; the guild which holds
/// it gets a minute for each minute. At the end, the online members of the guild with the most minutes, and the three
/// players who took the throne most often, get rewards.
/// </summary>
[PlugIn]
[Display(Name = nameof(PlugInResources.KingOfMuPlugIn_Name), Description = nameof(PlugInResources.KingOfMuPlugIn_Description), ResourceType = typeof(PlugInResources))]
[Guid("9F4C2B7E-1A63-4D58-B8E2-7C3A5F1D9E26")]
public class KingOfMuPlugIn : PeriodicTaskBasePlugIn<KingOfMuConfiguration, KingOfMuState>, ISupportDefaultCustomConfiguration, IDisabledByDefault
{
    private const int RewardedPlayers = 3;

    private static readonly TimeSpan CountInterval = TimeSpan.FromMinutes(1);

    /// <inheritdoc />
    public object CreateDefaultConfig() => KingOfMuConfiguration.CreateDefault();

    /// <summary>
    /// Lets the player take the throne for its guild.
    /// </summary>
    /// <param name="player">The player.</param>
    /// <returns>The async task.</returns>
    public async ValueTask TakeThroneAsync(Player player)
    {
        var state = this.GetStateByGameContext(player.GameContext);
        if (state.State != PeriodicTaskState.Started || this.Configuration is not { } configuration)
        {
            await player.ShowLocalizedBlueMessageAsync(nameof(PlayerMessage.KingOfMuNotRunning)).ConfigureAwait(false);
            return;
        }

        if (player.GuildStatus is not { } guildStatus
            || player.CurrentMap?.MapId != configuration.MapNumber
            || Math.Abs(player.Position.X - configuration.X) > configuration.Range
            || Math.Abs(player.Position.Y - configuration.Y) > configuration.Range
            || !player.IsAlive)
        {
            await player.ShowLocalizedBlueMessageAsync(nameof(PlayerMessage.KingOfMuWrongPlace), configuration.X, configuration.Y).ConfigureAwait(false);
            return;
        }

        if (player.GameContext is not IGameServerContext serverContext
            || (await serverContext.GuildServer.GetGuildListAsync(guildStatus.GuildId).ConfigureAwait(false)).Count < configuration.MinimumGuildMembers)
        {
            await player.ShowLocalizedBlueMessageAsync(nameof(PlayerMessage.KingOfMuGuildTooSmall), configuration.MinimumGuildMembers).ConfigureAwait(false);
            return;
        }

        if (state.OwnerGuildId == guildStatus.GuildId)
        {
            return;
        }

        var guildName = (await serverContext.GuildServer.GetGuildAsync(guildStatus.GuildId).ConfigureAwait(false))?.Name ?? "?";
        this.CountMinutes(state, force: true);
        state.OwnerGuildId = guildStatus.GuildId;
        state.OwnerGuildName = guildName;
        state.Captures.AddOrUpdate(player.Name, 1, (_, count) => count + 1);
        await state.Context.ShowGlobalLocalizedMessageAsync(MessageType.GoldenCenter, nameof(PlayerMessage.KingOfMuThroneTaken), player.Name, guildName).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public override async ValueTask ExecuteTaskAsync(GameContext gameContext)
    {
        await base.ExecuteTaskAsync(gameContext).ConfigureAwait(false);
        var state = this.GetStateByGameContext(gameContext);
        if (state.State == PeriodicTaskState.Started)
        {
            this.CountMinutes(state, force: false);
        }
    }

    /// <inheritdoc />
    protected override KingOfMuState CreateState(IGameContext gameContext) => new(gameContext);

    /// <inheritdoc />
    protected override ValueTask OnPrepareEventAsync(KingOfMuState state)
    {
        state.OwnerGuildId = null;
        state.OwnerGuildName = null;
        state.GuildMinutes.Clear();
        state.Captures.Clear();
        return ValueTask.CompletedTask;
    }

    /// <inheritdoc />
    protected override async ValueTask OnPreparedAsync(KingOfMuState state)
    {
        var minutes = (int)Math.Ceiling((this.Configuration?.PreStartMessageDelay ?? TimeSpan.Zero).TotalMinutes);
        await state.Context.ShowGlobalLocalizedMessageAsync(MessageType.GoldenCenter, nameof(PlayerMessage.KingOfMuStartsSoon), minutes, this.Configuration?.X ?? 0, this.Configuration?.Y ?? 0).ConfigureAwait(false);
    }

    /// <inheritdoc />
    protected override async ValueTask OnStartedAsync(KingOfMuState state)
    {
        state.LastCountUtc = DateTime.UtcNow;
        await state.Context.ShowGlobalLocalizedMessageAsync(MessageType.GoldenCenter, nameof(PlayerMessage.KingOfMuStarted)).ConfigureAwait(false);
    }

    /// <inheritdoc />
    protected override async ValueTask OnFinishedAsync(KingOfMuState state)
    {
        this.CountMinutes(state, force: true);
        var configuration = this.Configuration ?? KingOfMuConfiguration.CreateDefault();
        var players = await state.Context.GetPlayersAsync().ConfigureAwait(false);
        if (state.GuildMinutes.OrderByDescending(g => g.Value.Minutes).FirstOrDefault() is { Value.Minutes: > 0 } winner)
        {
            await state.Context.ShowGlobalLocalizedMessageAsync(MessageType.GoldenCenter, nameof(PlayerMessage.KingOfMuGuildWins), winner.Value.Name, winner.Value.Minutes).ConfigureAwait(false);
            foreach (var member in players.Where(p => p.GuildStatus?.GuildId == winner.Key))
            {
                await GiveRewardAsync(member, configuration.GuildRewards).ConfigureAwait(false);
            }
        }
        else
        {
            await state.Context.ShowGlobalLocalizedMessageAsync(MessageType.BlueNormal, nameof(PlayerMessage.KingOfMuNoWinner)).ConfigureAwait(false);
        }

        var rank = 0;
        foreach (var (name, captures) in state.Captures.OrderByDescending(c => c.Value).Take(RewardedPlayers))
        {
            rank++;
            await state.Context.ShowGlobalLocalizedMessageAsync(MessageType.BlueNormal, nameof(PlayerMessage.KingOfMuPlayerRank), rank, name, captures).ConfigureAwait(false);
            if (players.FirstOrDefault(p => p.Name.Equals(name, StringComparison.OrdinalIgnoreCase)) is { } player)
            {
                await GiveRewardAsync(player, configuration.PlayerRewards).ConfigureAwait(false);
            }
        }

        state.OwnerGuildId = null;
        state.OwnerGuildName = null;
    }

    private static async ValueTask GiveRewardAsync(Player player, IList<RewardItem> rewards)
    {
        if (rewards.DrawByWeight() is not { } reward)
        {
            return;
        }

        if (await player.TryGiveRewardAsync(reward).ConfigureAwait(false) is { } itemName)
        {
            await player.ShowLocalizedBlueMessageAsync(nameof(PlayerMessage.EventRewardReceived), itemName).ConfigureAwait(false);
        }
        else
        {
            await player.ShowLocalizedBlueMessageAsync(nameof(PlayerMessage.EventRewardInventoryFull)).ConfigureAwait(false);
        }
    }

    private void CountMinutes(KingOfMuState state, bool force)
    {
        var elapsed = DateTime.UtcNow - state.LastCountUtc;
        if (!force && elapsed < CountInterval)
        {
            return;
        }

        if (state.OwnerGuildId is { } guildId)
        {
            // Whole minutes count; the rest of a minute counts for the owner when it's taken or the event ends.
            var minutes = Math.Max(1, (int)Math.Round(elapsed.TotalMinutes));
            state.GuildMinutes.AddOrUpdate(guildId, (state.OwnerGuildName ?? "?", minutes), (_, entry) => (entry.Name, entry.Minutes + minutes));
        }

        state.LastCountUtc = DateTime.UtcNow;
    }
}
