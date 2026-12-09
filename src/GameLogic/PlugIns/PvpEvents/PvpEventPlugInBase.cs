// <copyright file="PvpEventPlugInBase.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlugIns.PvpEvents;

using System.ComponentModel;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.GameLogic.Pet;
using MUnique.OpenMU.GameLogic.PlugIns.PeriodicTasks;
using MUnique.OpenMU.GameLogic.Rewards;
using MUnique.OpenMU.Interfaces;

/// <summary>
/// The base of a PvP event: while it's announced, players register with its chat command; at the start, the participants
/// are warped into its area and fight; kills between them are counted, give no player killer penalty, and a participant
/// who dies spawns in the area again. At the end, the winners get a reward, and everybody goes back to town.
/// </summary>
/// <typeparam name="TConfiguration">The type of the configuration.</typeparam>
public abstract class PvpEventPlugInBase<TConfiguration> : PeriodicTaskBasePlugIn<TConfiguration, PvpEventState>,
    IPlayerAttackRestrictionPlugIn, IPlayerKillPenaltyExemptionPlugIn, IPlayerSpawnGateSelectionPlugIn, IAttackableGotKilledPlugIn
    where TConfiguration : PvpEventConfiguration
{
    /// <summary>
    /// Gets the name of the event, as the players see it.
    /// </summary>
    public abstract string EventName { get; }

    /// <summary>
    /// Gets the chat command with which players register.
    /// </summary>
    public abstract string JoinCommand { get; }

    /// <summary>
    /// Registers the player for the event.
    /// </summary>
    /// <param name="player">The player.</param>
    /// <returns>The async task.</returns>
    public async ValueTask RegisterAsync(Player player)
    {
        var state = this.GetStateByGameContext(player.GameContext);
        var configuration = this.Configuration;
        if (!state.IsRegistrationOpen || configuration is null)
        {
            await player.ShowLocalizedBlueMessageAsync(nameof(PlayerMessage.PvpEventRegistrationClosed), this.EventName).ConfigureAwait(false);
            return;
        }

        if (player.Level < configuration.MinimumLevel || player.CurrentMiniGame is not null || !player.IsAlive
            || !this.MayTakePart(player, state))
        {
            await player.ShowLocalizedBlueMessageAsync(nameof(PlayerMessage.PvpEventCannotTakePart), this.EventName).ConfigureAwait(false);
            return;
        }

        if (!state.Participants.TryAdd(player, new PvpParticipant(player)))
        {
            await player.ShowLocalizedBlueMessageAsync(nameof(PlayerMessage.PvpEventAlreadyRegistered), this.EventName).ConfigureAwait(false);
            return;
        }

        await player.ShowLocalizedBlueMessageAsync(nameof(PlayerMessage.PvpEventRegistered), this.EventName).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public void CheckAttack(Player attacker, Player defender, CancelEventArgs eventArgs)
    {
        var state = this.GetStateByGameContext(attacker.GameContext);
        if (state.GetFighter(attacker) is { Team: > 0 } attackingFighter
            && state.GetFighter(defender) is { } defendingFighter
            && attackingFighter.Team == defendingFighter.Team)
        {
            eventArgs.Cancel = true;
        }
    }

    /// <inheritdoc />
    public void CheckExemption(Player attacker, Player defender, PlayerKillPenaltyExemptionArgs eventArgs)
    {
        var state = this.GetStateByGameContext(attacker.GameContext);
        if (state.GetFighter(attacker) is not null && state.GetFighter(defender) is not null)
        {
            eventArgs.IsExempted = true;
        }
    }

    /// <inheritdoc />
    public async ValueTask SelectSpawnGateAsync(Player player, SpawnGateSelectionArgs args)
    {
        var state = this.GetStateByGameContext(player.GameContext);
        if (state.GetFighter(player) is { } fighter && await this.CreateStartGateAsync(fighter, state).ConfigureAwait(false) is { } gate)
        {
            args.Gate = gate;
        }
    }

    /// <inheritdoc />
    public async ValueTask AttackableGotKilledAsync(IAttackable killed, IAttacker? killer)
    {
        if (killed is not Player killedPlayer)
        {
            return;
        }

        var killerPlayer = killer as Player ?? (killer as AttackerSurrogate)?.Owner;
        var state = this.GetStateByGameContext(killedPlayer.GameContext);
        if (state.GetFighter(killedPlayer) is not { } killedFighter)
        {
            return;
        }

        killedFighter.Deaths++;
        if (killerPlayer is not null && state.GetFighter(killerPlayer) is { } killerFighter && killerFighter != killedFighter)
        {
            killerFighter.Kills++;
            await this.OnKillAsync(state, killerFighter, killedFighter).ConfigureAwait(false);
        }
    }

    /// <summary>
    /// Determines whether the player may take part, e.g. by its class.
    /// </summary>
    /// <param name="player">The player.</param>
    /// <param name="state">The state.</param>
    /// <returns><c>true</c>, if the player may take part.</returns>
    protected virtual bool MayTakePart(Player player, PvpEventState state) => true;

    /// <summary>
    /// Assigns the teams to the participants, before they're warped into the area.
    /// </summary>
    /// <param name="participants">The participants.</param>
    protected virtual void AssignTeams(IReadOnlyList<PvpParticipant> participants)
    {
    }

    /// <summary>
    /// Gets the area into which a participant is warped: by default the whole area of the event.
    /// </summary>
    /// <param name="participant">The participant.</param>
    /// <param name="configuration">The configuration.</param>
    /// <returns>The area.</returns>
    protected virtual (byte X1, byte Y1, byte X2, byte Y2) GetStartArea(PvpParticipant participant, TConfiguration configuration)
        => (configuration.X1, configuration.Y1, configuration.X2, configuration.Y2);

    /// <summary>
    /// Is called when a participant killed another one.
    /// </summary>
    /// <param name="state">The state.</param>
    /// <param name="killer">The killer.</param>
    /// <param name="killed">The killed participant.</param>
    /// <returns>The async task.</returns>
    protected virtual ValueTask OnKillAsync(PvpEventState state, PvpParticipant killer, PvpParticipant killed) => ValueTask.CompletedTask;

    /// <summary>
    /// Determines the winners at the end, and announces the result.
    /// </summary>
    /// <param name="state">The state.</param>
    /// <returns>The winners.</returns>
    protected abstract ValueTask<IReadOnlyCollection<PvpParticipant>> DetermineWinnersAsync(PvpEventState state);

    /// <inheritdoc />
    protected override PvpEventState CreateState(IGameContext gameContext) => new(gameContext);

    /// <inheritdoc />
    protected override ValueTask OnPrepareEventAsync(PvpEventState state)
    {
        state.Participants.Clear();
        state.IsRegistrationOpen = true;
        return ValueTask.CompletedTask;
    }

    /// <inheritdoc />
    protected override async ValueTask OnPreparedAsync(PvpEventState state)
    {
        var minutes = (int)Math.Ceiling((this.Configuration?.PreStartMessageDelay ?? TimeSpan.Zero).TotalMinutes);
        await state.Context.ShowGlobalLocalizedMessageAsync(MessageType.GoldenCenter, nameof(PlayerMessage.PvpEventStartsSoon), this.EventName, minutes, this.JoinCommand).ConfigureAwait(false);
    }

    /// <inheritdoc />
    protected override async ValueTask OnStartedAsync(PvpEventState state)
    {
        state.IsRegistrationOpen = false;
        foreach (var participant in state.Participants.Values.Where(p => p.Player.PlayerState.CurrentState != PlayerState.EnteredWorld || p.Player.CurrentMiniGame is not null).ToList())
        {
            state.Participants.TryRemove(participant.Player, out _);
        }

        var participants = state.Participants.Values.ToList();
        if (this.Configuration is not { } configuration || participants.Count < Math.Max(configuration.MinimumParticipants, 1))
        {
            state.Participants.Clear();
            state.NextRunUtc = DateTime.UtcNow;
            await state.Context.ShowGlobalLocalizedMessageAsync(MessageType.BlueNormal, nameof(PlayerMessage.PvpEventCancelled), this.EventName).ConfigureAwait(false);
            return;
        }

        this.AssignTeams(participants);
        state.IsFighting = true;
        foreach (var participant in participants)
        {
            if (await this.CreateStartGateAsync(participant, state).ConfigureAwait(false) is { } gate)
            {
                await participant.Player.WarpToAsync(gate).ConfigureAwait(false);
            }
        }

        await state.Context.ShowGlobalLocalizedMessageAsync(MessageType.GoldenCenter, nameof(PlayerMessage.PvpEventStarted), this.EventName, participants.Count).ConfigureAwait(false);
    }

    /// <inheritdoc />
    protected override async ValueTask OnFinishedAsync(PvpEventState state)
    {
        if (!state.IsFighting)
        {
            return;
        }

        var winners = await this.DetermineWinnersAsync(state).ConfigureAwait(false);
        state.IsFighting = false;
        foreach (var winner in winners)
        {
            await this.GiveRewardAsync(winner.Player).ConfigureAwait(false);
        }

        foreach (var participant in state.Participants.Values)
        {
            await WarpHomeAsync(participant.Player).ConfigureAwait(false);
        }

        state.Participants.Clear();
    }

    /// <summary>
    /// Gives a reward of the configuration to the player.
    /// </summary>
    /// <param name="player">The player.</param>
    /// <returns>The async task.</returns>
    protected async ValueTask GiveRewardAsync(Player player)
    {
        if ((this.Configuration?.Rewards ?? []).DrawByWeight() is not { } reward)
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

    private static async ValueTask WarpHomeAsync(Player player)
    {
        if (player.PlayerState.CurrentState != PlayerState.EnteredWorld
            || player.SelectedCharacter?.CharacterClass?.HomeMap is not { } homeMap
            || await player.GameContext.GetMapAsync((ushort)homeMap.Number).ConfigureAwait(false) is not { SafeZoneSpawnGate: { } gate })
        {
            return;
        }

        await player.WarpToAsync(gate).ConfigureAwait(false);
    }

    private async ValueTask<ExitGate?> CreateStartGateAsync(PvpParticipant participant, PvpEventState state)
    {
        if (this.Configuration is not { } configuration
            || await state.Context.GetMapAsync((ushort)configuration.MapNumber).ConfigureAwait(false) is not { } map)
        {
            return null;
        }

        var (x1, y1, x2, y2) = this.GetStartArea(participant, configuration);
        return new Persistence.BasicModel.ExitGate
        {
            Map = map.Definition,
            X1 = x1,
            Y1 = y1,
            X2 = x2,
            Y2 = y2,
        };
    }
}
