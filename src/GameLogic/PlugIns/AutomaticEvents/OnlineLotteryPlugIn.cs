// <copyright file="OnlineLotteryPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlugIns.AutomaticEvents;

using System.Runtime.InteropServices;
using MUnique.OpenMU.GameLogic.Offline;
using MUnique.OpenMU.GameLogic.PlugIns.PeriodicTasks;
using MUnique.OpenMU.GameLogic.Rewards;
using MUnique.OpenMU.Interfaces;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// The online lottery: announced some minutes before, it draws a winner among the online players, who gets a reward.
/// </summary>
[PlugIn]
[Display(Name = nameof(PlugInResources.OnlineLotteryPlugIn_Name), Description = nameof(PlugInResources.OnlineLotteryPlugIn_Description), ResourceType = typeof(PlugInResources))]
[Guid("8A3E6D1F-5C27-4B94-A8E3-2D7F1B9C4E56")]
public class OnlineLotteryPlugIn : PeriodicTaskBasePlugIn<OnlineLotteryConfiguration, PeriodicTaskGameServerState>, ISupportDefaultCustomConfiguration, IDisabledByDefault
{
    /// <inheritdoc />
    public object CreateDefaultConfig() => OnlineLotteryConfiguration.CreateDefault();

    /// <inheritdoc />
    protected override PeriodicTaskGameServerState CreateState(IGameContext gameContext) => new(gameContext);

    /// <inheritdoc />
    protected override ValueTask OnPrepareEventAsync(PeriodicTaskGameServerState state) => ValueTask.CompletedTask;

    /// <inheritdoc />
    protected override async ValueTask OnPreparedAsync(PeriodicTaskGameServerState state)
    {
        var minutes = (int)Math.Ceiling((this.Configuration?.PreStartMessageDelay ?? TimeSpan.Zero).TotalMinutes);
        await state.Context.ShowGlobalLocalizedMessageAsync(MessageType.BlueNormal, nameof(PlayerMessage.LotteryStartsSoon), minutes).ConfigureAwait(false);
    }

    /// <inheritdoc />
    protected override async ValueTask OnStartedAsync(PeriodicTaskGameServerState state)
    {
        var configuration = this.Configuration ?? OnlineLotteryConfiguration.CreateDefault();
        var candidates = (await state.Context.GetPlayersAsync().ConfigureAwait(false))
            .Where(p => p is not OfflinePlayer
                        && p.PlayerState.CurrentState == PlayerState.EnteredWorld
                        && p.SelectedCharacter?.CharacterStatus < CharacterStatus.GameMaster
                        && (configuration.MapNumber is not { } map || p.CurrentMap?.MapId == map))
            .ToList();
        if (candidates.Count == 0)
        {
            await state.Context.ShowGlobalLocalizedMessageAsync(MessageType.BlueNormal, nameof(PlayerMessage.LotteryNoWinner)).ConfigureAwait(false);
            return;
        }

        var winner = candidates[Rand.NextInt(0, candidates.Count)];
        await state.Context.ShowGlobalLocalizedMessageAsync(MessageType.GoldenCenter, nameof(PlayerMessage.LotteryWinner), winner.Name).ConfigureAwait(false);
        if (configuration.Rewards.DrawByWeight() is { } reward)
        {
            if (await winner.TryGiveRewardAsync(reward).ConfigureAwait(false) is { } itemName)
            {
                await winner.ShowLocalizedBlueMessageAsync(nameof(PlayerMessage.EventRewardReceived), itemName).ConfigureAwait(false);
            }
            else
            {
                await winner.ShowLocalizedBlueMessageAsync(nameof(PlayerMessage.EventRewardInventoryFull)).ConfigureAwait(false);
            }
        }
    }

    /// <inheritdoc />
    protected override ValueTask OnFinishedAsync(PeriodicTaskGameServerState state) => ValueTask.CompletedTask;
}
