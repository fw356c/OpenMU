// <copyright file="CastleSiegeOwnerBenefitPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.CastleSiege;

using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Threading;
using MUnique.OpenMU.AttributeSystem;
using MUnique.OpenMU.GameLogic.Attributes;
using MUnique.OpenMU.GameLogic.PlayerActions.Items;
using MUnique.OpenMU.GameLogic.PlugIns;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// The benefits of the alliance which owns the castle: additional experience, item drop rate and chaos machine
/// success rate for all members of the guilds of the alliance (or of the guild, if it has no alliance), as long
/// as it owns the castle. The membership is checked periodically, so changes of the owner or of the guild of a
/// player apply after <see cref="CastleSiegeOwnerBenefitConfiguration.CheckIntervalSeconds"/> at the latest.
/// It's a feature plugin, so that the crafting dialog can show its crafting bonus separately.
/// </summary>
[PlugIn]
[Display(Name = nameof(PlugInResources.CastleSiegeOwnerBenefitPlugIn_Name), Description = nameof(PlugInResources.CastleSiegeOwnerBenefitPlugIn_Description), ResourceType = typeof(PlugInResources))]
[Guid("C4F1A9E2-7B3D-4E86-9A5C-2D8B6F0E1A47")]
public sealed class CastleSiegeOwnerBenefitPlugIn : IFeaturePlugIn, IPeriodicTaskPlugIn, IPlayerStateChangedPlugIn, ISupportCustomConfiguration<CastleSiegeOwnerBenefitConfiguration>, ISupportDefaultCustomConfiguration
{
    private readonly CastleSiegeTaxProvider _taxProvider = new();

    /// <summary>
    /// The elements of the players, which are attached to their attribute systems.
    /// </summary>
    private readonly ConditionalWeakTable<Player, BenefitElements> _elements = new();

    private readonly ConcurrentDictionary<IGameContext, DateTime> _nextChecks = new();

    private readonly ConcurrentDictionary<IGameContext, int> _runningChecks = new();

    private int _isSubscribedToDeactivation;

    /// <inheritdoc />
    public CastleSiegeOwnerBenefitConfiguration? Configuration { get; set; }

    /// <inheritdoc />
    public object CreateDefaultConfig() => new CastleSiegeOwnerBenefitConfiguration();

    /// <inheritdoc />
    public async ValueTask ExecuteTaskAsync(GameContext gameContext)
    {
        var configuration = this.Configuration ??= new CastleSiegeOwnerBenefitConfiguration();
        var now = DateTime.UtcNow;
        if (this._nextChecks.TryGetValue(gameContext, out var nextCheck) && nextCheck > now)
        {
            return;
        }

        if (this._runningChecks.GetOrAdd(gameContext, 0) != 0
            || !this._runningChecks.TryUpdate(gameContext, 1, 0))
        {
            return;
        }

        try
        {
            this._nextChecks[gameContext] = now.AddSeconds(Math.Max(1, configuration.CheckIntervalSeconds));
            this.SubscribeToDeactivation(gameContext.PlugInManager);
            foreach (var player in await gameContext.GetPlayersAsync().ConfigureAwait(false))
            {
                if (player.PlayerState.CurrentState == PlayerState.EnteredWorld)
                {
                    await this.UpdatePlayerAsync(player, configuration).ConfigureAwait(false);
                }
            }
        }
        catch (Exception ex)
        {
            gameContext.LoggerFactory.CreateLogger<CastleSiegeOwnerBenefitPlugIn>().LogError(ex, "Unexpected error when updating the benefits of the castle owner.");
        }
        finally
        {
            this._runningChecks[gameContext] = 0;
        }
    }

    /// <summary>
    /// Gets the crafting bonus in percentage points which this plugin currently gives to the player.
    /// </summary>
    /// <param name="player">The player.</param>
    /// <returns>The crafting bonus in percentage points.</returns>
    public int GetCraftingBonus(Player player)
    {
        return this._elements.TryGetValue(player, out var elements) ? elements.CraftingBonus : 0;
    }

    /// <inheritdoc />
    public void ForceStart()
    {
        this._nextChecks.Clear();
    }

    /// <inheritdoc />
    public async ValueTask PlayerStateChangedAsync(Player player, State previousState, State currentState)
    {
        if (currentState.IsDisconnectedOrFinished())
        {
            if (this._elements.TryGetValue(player, out var elements) && this._elements.Remove(player))
            {
                elements.Detach();
            }

            return;
        }

        if (currentState == PlayerState.EnteredWorld)
        {
            await this.UpdatePlayerAsync(player, this.Configuration ??= new CastleSiegeOwnerBenefitConfiguration()).ConfigureAwait(false);
        }
    }

    /// <summary>
    /// Updates the benefits of the player, depending on its membership in the alliance of the castle owner.
    /// </summary>
    /// <param name="player">The player.</param>
    /// <param name="configuration">The configuration.</param>
    internal async ValueTask UpdatePlayerAsync(Player player, CastleSiegeOwnerBenefitConfiguration configuration)
    {
        var hasBenefits = configuration is not { ExperienceBonusPercentage: 0, ItemDropBonusPercentage: 0, CraftingBonusPercentage: 0 }
                          && await this._taxProvider.IsExemptAsync(player, CastleSiegeContextResolver.GetContext(player)).ConfigureAwait(false);
        var previousCraftingBonus = this.GetCraftingBonus(player);
        this.ApplyBenefits(player, configuration, hasBenefits);
        if (this.GetCraftingBonus(player) != previousCraftingBonus)
        {
            await player.ShowCraftingBonusAsync().ConfigureAwait(false);
        }
    }

    /// <summary>
    /// Applies or removes the benefits of the player.
    /// </summary>
    /// <param name="player">The player.</param>
    /// <param name="configuration">The configuration.</param>
    /// <param name="hasBenefits">If set to <c>true</c>, the player belongs to the alliance of the castle owner.</param>
    internal void ApplyBenefits(Player player, CastleSiegeOwnerBenefitConfiguration configuration, bool hasBenefits)
    {
        if (player.Attributes is not { } attributes)
        {
            return;
        }

        if (!this._elements.TryGetValue(player, out var elements))
        {
            if (!hasBenefits)
            {
                return;
            }

            elements = new BenefitElements();
            this._elements.AddOrUpdate(player, elements);
        }

        // The player gets new attributes each time it enters the world with a character.
        elements.EnsureAttachedTo(attributes);
        elements.Apply(hasBenefits ? configuration : null);
    }

    private void SubscribeToDeactivation(PlugInManager plugInManager)
    {
        if (Interlocked.Exchange(ref this._isSubscribedToDeactivation, 1) == 0)
        {
            plugInManager.PlugInDeactivated += this.OnPlugInDeactivated;
        }
    }

    private void OnPlugInDeactivated(object? sender, PlugInEventArgs e)
    {
        if (e.PlugInType != this.GetType())
        {
            return;
        }

        // The elements stay attached, but without an effect, until the plugin is activated again.
        foreach (var (_, elements) in this._elements)
        {
            elements.Apply(null);
        }

        this._nextChecks.Clear();
    }

    /// <summary>
    /// The elements of the benefits of one player.
    /// </summary>
    private sealed class BenefitElements
    {
        private readonly SimpleElement _experienceMultiplier = new(1.0f, AggregateType.Multiplicate);

        private readonly SimpleElement _itemDropRateBonus = new(0, AggregateType.AddRaw);

        private readonly SimpleElement _craftingBonus = new(0, AggregateType.AddRaw);

        private IAttributeSystem? _attributes;

        public int CraftingBonus => (int)this._craftingBonus.Value;

        public void EnsureAttachedTo(IAttributeSystem attributes)
        {
            if (ReferenceEquals(this._attributes, attributes))
            {
                return;
            }

            this.Detach();
            this._attributes = attributes;
            attributes.AddElement(this._experienceMultiplier, Stats.ExperienceRate);
            attributes.AddElement(this._experienceMultiplier, Stats.MasterExperienceRate);
            attributes.AddElement(this._itemDropRateBonus, Stats.BonusItemDropRate);
            attributes.AddElement(this._craftingBonus, Stats.CraftingBonusPercentage);
        }

        public void Detach()
        {
            if (this._attributes is not { } attributes)
            {
                return;
            }

            this._attributes = null;
            attributes.RemoveElement(this._experienceMultiplier, Stats.ExperienceRate);
            attributes.RemoveElement(this._experienceMultiplier, Stats.MasterExperienceRate);
            attributes.RemoveElement(this._itemDropRateBonus, Stats.BonusItemDropRate);
            attributes.RemoveElement(this._craftingBonus, Stats.CraftingBonusPercentage);
        }

        public void Apply(CastleSiegeOwnerBenefitConfiguration? configuration)
        {
            SetValue(this._experienceMultiplier, 1f + ((configuration?.ExperienceBonusPercentage ?? 0) / 100f));
            SetValue(this._itemDropRateBonus, (configuration?.ItemDropBonusPercentage ?? 0) / 100f);
            SetValue(this._craftingBonus, configuration?.CraftingBonusPercentage ?? 0);
        }

        private static void SetValue(SimpleElement element, float value)
        {
            if (Math.Abs(element.Value - value) > float.Epsilon)
            {
                element.Value = value;
            }
        }
    }
}
