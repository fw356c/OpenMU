// <copyright file="ResetCharacterAction.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.Resets;

using MUnique.OpenMU.GameLogic.Attributes;
using MUnique.OpenMU.GameLogic.NPC;
using MUnique.OpenMU.GameLogic.PlayerActions;
using MUnique.OpenMU.GameLogic.PlugIns.ChatCommands;
using MUnique.OpenMU.GameLogic.Views.Character;
using MUnique.OpenMU.GameLogic.Views.Inventory;
using MUnique.OpenMU.GameLogic.Views.Login;
using MUnique.OpenMU.GameLogic.Views.NPC;
using MUnique.OpenMU.GameLogic.Views.World;

/// <summary>
/// Action to reset a character.
/// </summary>
public class ResetCharacterAction
{
    private readonly Player _player;
    private readonly NonPlayerCharacter? _npc;
    private readonly LogoutAction _logoutAction = new();

    /// <summary>
    /// Initializes a new instance of the <see cref="ResetCharacterAction"/> class.
    /// </summary>
    /// <param name="player">Player to reset.</param>
    /// <param name="npc">NPC which the player talks to to initiate the reset action.</param>
    public ResetCharacterAction(Player player, NonPlayerCharacter? npc = null)
    {
        this._player = player;
        this._npc = npc;
    }

    /// <summary>
    /// Reset specific character.
    /// </summary>
    public async ValueTask ResetCharacterAsync()
    {
        var resetFeature = this._player.GameContext.FeaturePlugIns.GetPlugIn<ResetFeaturePlugIn>();
        if (resetFeature is null)
        {
            await this.ShowMessageAsync(nameof(PlayerMessage.ResetNotEnabled)).ConfigureAwait(false);
            return;
        }

        if (this._player.PlayerState.CurrentState != PlayerState.EnteredWorld && this._npc is null)
        {
            await this.ShowMessageAsync(nameof(PlayerMessage.CantResetWithOpenedWindows)).ConfigureAwait(false);
            return;
        }

        if (this._player.Attributes is null || this._player.SelectedCharacter is null)
        {
            await this.ShowMessageAsync(nameof(PlayerMessage.NotEnteredTheGame)).ConfigureAwait(false);
            return;
        }

        var configuration = resetFeature.Configuration;
        if (configuration is null)
        {
            await this.ShowMessageAsync(nameof(PlayerMessage.ResetNotConfigured)).ConfigureAwait(false);
            return;
        }

        var resetProgression = ResetProgressionCalculator.Calculate(this.GetResetCount(), (int)this._player.Attributes[Stats.PointsPerReset], configuration, this._player.Attributes[Stats.IsVip] > 0);

        if (this._player.Level < configuration.RequiredLevel)
        {
            await this.ShowMessageAsync(nameof(PlayerMessage.RequiredLevelForReset), configuration.RequiredLevel).ConfigureAwait(false);
            return;
        }

        if (configuration.ResetLimit > 0 && resetProgression.NextResetCount > configuration.ResetLimit)
        {
            await this.ShowMessageAsync(nameof(PlayerMessage.MaximumResetsReached), configuration.ResetLimit).ConfigureAwait(false);
            return;
        }

        if (!await this.TryConsumeResetCostsAsync(configuration, resetProgression).ConfigureAwait(false))
        {
            return;
        }

        this._player.IsResetting = true;
        try
        {
            await this.ApplyResetAsync(configuration, resetProgression).ConfigureAwait(false);
        }
        finally
        {
            this._player.IsResetting = false;
        }
    }

    /// <summary>
    /// Determines whether the reset moves the character home: not for a VIP account, if it keeps its position.
    /// </summary>
    /// <param name="player">The player.</param>
    /// <param name="configuration">The reset configuration.</param>
    /// <returns><c>true</c>, if the character is moved home.</returns>
    internal static bool MovesHome(Player player, ResetConfiguration configuration)
    {
        return configuration.MoveHome
               && !(configuration.VipKeepsPosition && player.Attributes?[Stats.IsVip] > 0);
    }

    /// <summary>
    /// Gets the total experience a character has when it reaches the given level.
    /// A reset which starts above level 1 has to start with this amount; otherwise the
    /// character has to collect the experience of all lower levels again before the next
    /// level up, and the client's experience bar stays empty until then.
    /// </summary>
    /// <param name="gameContext">The game context with the experience table.</param>
    /// <param name="level">The level.</param>
    /// <returns>The total experience at the start of the level.</returns>
    internal static long GetExperienceForLevel(IGameContext gameContext, int level)
    {
        var experienceTable = gameContext.ExperienceTable;
        if (level <= 0 || experienceTable.Length == 0)
        {
            return 0;
        }

        return experienceTable[Math.Min(level, experienceTable.Length - 1)];
    }

    private async ValueTask ApplyResetAsync(ResetConfiguration configuration, ResetProgression resetProgression)
    {
        this._player.Logger.LogInformation("Player {Player} resets at level {Level}: reset {ResetCount}.", this._player, this._player.Level, resetProgression.NextResetCount);
        this._player.Attributes![Stats.Resets] = resetProgression.NextResetCount;
        this._player.Attributes![Stats.Level] = configuration.LevelAfterReset;
        this._player.SelectedCharacter!.Experience = GetExperienceForLevel(this._player.GameContext, configuration.LevelAfterReset);
        this.UpdateStats(configuration, resetProgression);

        // The character comes back between the monsters, if it keeps its position. So it gets the points of /auto and its
        // full life before that, and not after the next kill or level up.
        await AutoStatPoints.DistributeAsync(this._player).ConfigureAwait(false);
        this._player.SetReclaimableAttributesToMaximum();

        var resendCharacter = !configuration.LogOut && this.RequiresCharacterResend(configuration);
        var moveHome = this.MovesHome(configuration);
        if (moveHome && !resendCharacter)
        {
            await this.MoveHomeAsync(warp: !configuration.LogOut).ConfigureAwait(false);
        }

        if (configuration.LogOut)
        {
            await this._logoutAction.LogoutAsync(this._player, LogoutType.BackToCharacterSelection).ConfigureAwait(false);
        }
        else
        {
            await this.UpdateClientStatsAsync(configuration).ConfigureAwait(false);
        }
    }

    private async ValueTask ShowMessageAsync(string messageKey, params object?[] args)
    {
        var message = this._player.GetLocalizedMessage(messageKey, args);

        if (this._npc is null)
        {
            await this._player.ShowBlueMessageAsync(message).ConfigureAwait(false);
            return;
        }

        await this._player.InvokeViewPlugInAsync<IShowMessageOfObjectPlugIn>(p => p.ShowMessageOfObjectAsync(message, this._npc)).ConfigureAwait(false);
    }

    private int GetResetCount()
    {
        return (int)this._player.Attributes![Stats.Resets];
    }

    private async ValueTask<bool> TryConsumeResetCostsAsync(ResetConfiguration configuration, ResetProgression resetProgression)
    {
        var requiredItems = await this.GetRequiredItemsToConsumeAsync(configuration, resetProgression.RequiredItemAmount).ConfigureAwait(false);
        if (requiredItems is null)
        {
            return false;
        }

        if (this._player.Money < resetProgression.RequiredZen)
        {
            await this.ShowMessageAsync(nameof(PlayerMessage.NotEnoughMoneyForReset), resetProgression.RequiredZen).ConfigureAwait(false);
            return false;
        }

        if (resetProgression.RequiredZen > 0 && !this._player.TryRemoveMoney(resetProgression.RequiredZen))
        {
            await this.ShowMessageAsync(nameof(PlayerMessage.NotEnoughMoneyForReset), resetProgression.RequiredZen).ConfigureAwait(false);
            return false;
        }

        foreach (var item in requiredItems)
        {
            await this._player.DestroyInventoryItemAsync(item).ConfigureAwait(false);
        }

        return true;
    }

    private async ValueTask<IList<Item>?> GetRequiredItemsToConsumeAsync(ResetConfiguration configuration, int requiredItemAmount)
    {
        if (requiredItemAmount <= 0 || configuration.RequiredResetItem is null)
        {
            return [];
        }

        if (this._player.Inventory is null)
        {
            return null;
        }

        var requiredDefinition = configuration.RequiredResetItem;
        var requiredItems = this._player.Inventory.Items
            .Where(item => item.Definition is { } definition
                           && definition.Group == requiredDefinition.Group
                           && definition.Number == requiredDefinition.Number)
            .Take(requiredItemAmount)
            .ToList();
        if (requiredItems.Count < requiredItemAmount)
        {
            await this.ShowMessageAsync(
                nameof(PlayerMessage.NotEnoughItemsForReset),
                requiredItemAmount,
                configuration.RequiredResetItem.Name).ConfigureAwait(false);
            return null;
        }

        return requiredItems;
    }

    private void UpdateStats(ResetConfiguration configuration, ResetProgression resetProgression)
    {
        if (configuration.ResetStats)
        {
            this._player.SelectedCharacter!.CharacterClass!.StatAttributes
                .Where(s => s.IncreasableByPlayer)
                .Where(s => !configuration.KeepCommand || s.Attribute != Stats.BaseLeadership)
                .ForEach(s => this._player.Attributes![s.Attribute] = s.BaseValue);
        }

        if (configuration.ReplacePointsPerReset)
        {
            this._player.SelectedCharacter!.LevelUpPoints = resetProgression.TotalPointsAfterReset;
        }
        else
        {
            this._player.SelectedCharacter!.LevelUpPoints += resetProgression.PointsForReset;
        }
    }

    private bool MovesHome(ResetConfiguration configuration) => MovesHome(this._player, configuration);

    private async ValueTask MoveHomeAsync(bool warp)
    {
        var homeMapDef = this._player.SelectedCharacter!.CharacterClass!.HomeMap;
        if (homeMapDef is { }
            && await this._player.GameContext.GetMapAsync((ushort)homeMapDef.Number).ConfigureAwait(false) is { SafeZoneSpawnGate: { } spawnGate })
        {
            if (warp)
            {
                // Without a logout, the client has to be told about the new position, too.
                await this._player.WarpToAsync(spawnGate).ConfigureAwait(false);
                return;
            }

            this._player.SelectedCharacter.PositionX = (byte)Rand.NextInt(spawnGate.X1, spawnGate.X2);
            this._player.SelectedCharacter.PositionY = (byte)Rand.NextInt(spawnGate.Y1, spawnGate.Y2);
            this._player.SelectedCharacter.CurrentMap = spawnGate.Map;
            this._player.Rotation = spawnGate.Direction;
        }
    }

    /// <summary>
    /// Determines whether the client gets the complete character information again, because it has no message
    /// to update the base stats while playing, like the original season 6 client.
    /// </summary>
    private bool RequiresCharacterResend(ResetConfiguration configuration)
    {
        return configuration.ResetStats && this._player.ViewPlugIns.GetPlugIn<IUpdateCharacterBaseStatsPlugIn>() is null;
    }

    private async ValueTask UpdateClientStatsAsync(ResetConfiguration configuration)
    {
        if (this.RequiresCharacterResend(configuration))
        {
            await this.ResendCharacterAsync(configuration).ConfigureAwait(false);
            return;
        }

        if (configuration.ResetStats)
        {
            await this._player.InvokeViewPlugInAsync<IUpdateCharacterBaseStatsPlugIn>(p => p.UpdateCharacterBaseStatsAsync()).ConfigureAwait(false);
        }

        await this._player.InvokeViewPlugInAsync<IUpdateLevelPlugIn>(p => p.UpdateLevelAsync()).ConfigureAwait(false);
    }

    /// <summary>
    /// Sends the complete character information, like when entering the game, which includes the level,
    /// the stats and the level up points. The client creates its character again with it, so the old one
    /// is removed from its view before, and the character is warped afterwards to show it at its position.
    /// The level is sent with the level up message, because the client takes it only from there.
    /// Without removing it, the client showed the character twice.
    /// </summary>
    private async ValueTask ResendCharacterAsync(ResetConfiguration configuration)
    {
        var player = this._player;
        await player.InvokeViewPlugInAsync<IObjectsOutOfScopePlugIn>(p => p.ObjectsOutOfScopeAsync(player.GetAsEnumerable())).ConfigureAwait(false);
        await player.InvokeViewPlugInAsync<IUpdateCharacterStatsPlugIn>(p => p.UpdateCharacterStatsAsync()).ConfigureAwait(false);
        await player.InvokeViewPlugInAsync<IUpdateInventoryListPlugIn>(p => p.UpdateInventoryListAsync()).ConfigureAwait(false);

        // The character information doesn't change the level which the client shows, only the level up message does.
        await player.InvokeViewPlugInAsync<IUpdateLevelPlugIn>(p => p.UpdateLevelAsync()).ConfigureAwait(false);

        var homeMapDefinition = player.SelectedCharacter!.CharacterClass!.HomeMap;
        if (this.MovesHome(configuration)
            && homeMapDefinition is { }
            && await player.GameContext.GetMapAsync((ushort)homeMapDefinition.Number).ConfigureAwait(false) is { SafeZoneSpawnGate: { } spawnGate })
        {
            await player.WarpToAsync(spawnGate).ConfigureAwait(false);
            return;
        }

        var currentGate = new Persistence.BasicModel.ExitGate
        {
            Map = player.CurrentMap!.Definition,
            X1 = player.Position.X,
            X2 = player.Position.X,
            Y1 = player.Position.Y,
            Y2 = player.Position.Y,
        };
        await player.WarpToAsync(currentGate).ConfigureAwait(false);
    }
}
