// <copyright file="CustomJewelConsumeHandlerPlugInBase.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlayerActions.ItemConsumeActions.CustomJewels;

using MUnique.OpenMU.DataModel.Configuration.Items;
using MUnique.OpenMU.GameLogic.Attributes;
using MUnique.OpenMU.GameLogic.Views.Inventory;
using MUnique.OpenMU.Persistence;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// The base of the custom jewels of the Season 2 server, which are dropped on an item of the inventory, like a
/// Jewel of Bless. Each jewel improves one thing of the item (its level, skill, luck, option, excellent options,
/// ancient set) or all of them (full). A jewel which can't improve the item stays in the inventory. With the
/// <see cref="CustomJewelConfiguration.SuccessRatePercentage"/> it succeeds; otherwise it's used up and the item
/// stays as it was.
/// </summary>
public abstract class CustomJewelConsumeHandlerPlugInBase : BaseConsumeHandlerPlugIn, ISupportCustomConfiguration<CustomJewelConfiguration>, ISupportDefaultCustomConfiguration
{
    /// <summary>
    /// The item group of the custom jewels.
    /// </summary>
    public const byte ItemGroup = 14;

    /// <summary>
    /// The item number of the jewel of level; the others follow it.
    /// </summary>
    public const short FirstItemNumber = 180;

    /// <summary>
    /// The highest group of weapons; the shields have the next one.
    /// </summary>
    private const byte LastWeaponGroup = 5;

    private const byte ShieldGroup = 6;

    private const byte FirstArmorGroup = 7;

    private const byte LastArmorGroup = 11;

    /// <inheritdoc />
    public CustomJewelConfiguration? Configuration { get; set; }

    /// <summary>
    /// Gets the configuration, or the default one if none is set.
    /// </summary>
    protected CustomJewelConfiguration EffectiveConfiguration => this.Configuration ??= new CustomJewelConfiguration();

    /// <inheritdoc />
    public object CreateDefaultConfig() => new CustomJewelConfiguration();

    /// <inheritdoc />
    public override async ValueTask<bool> ConsumeItemAsync(Player player, Item item, Item? targetItem, FruitUsage fruitUsage)
    {
        if (player.PlayerState.CurrentState != PlayerState.EnteredWorld
            || targetItem?.Definition is null
            || targetItem.ItemSlot <= InventoryConstants.LastEquippableItemSlotIndex
            || !this.CheckPreconditions(player, item)
            || !this.IsTarget(targetItem)
            || !this.CanImprove(targetItem))
        {
            // Like a Jewel of Bless on an equipped item or a jewel without an effect: nothing happens, the jewel stays.
            return false;
        }

        if (Rand.NextRandomBool(this.EffectiveConfiguration.SuccessRatePercentage / 100.0))
        {
            this.Improve(targetItem, player.PersistenceContext);
        }

        await this.ConsumeSourceItemAsync(player, item).ConfigureAwait(false);
        await player.InvokeViewPlugInAsync<IItemUpgradedPlugIn>(p => p.ItemUpgradedAsync(targetItem)).ConfigureAwait(false);
        return true;
    }

    /// <summary>
    /// Determines whether the jewel can improve the item.
    /// </summary>
    /// <param name="item">The item.</param>
    /// <returns><c>true</c>, if the jewel would change the item.</returns>
    protected internal abstract bool CanImprove(Item item);

    /// <summary>
    /// Improves the item.
    /// </summary>
    /// <param name="item">The item.</param>
    /// <param name="context">The persistence context of the player, which creates the new option links.</param>
    protected internal abstract void Improve(Item item, IContext context);

    /// <summary>
    /// Gets the luck option which the item can have; <c>null</c>, if it can't have luck.
    /// </summary>
    /// <param name="item">The item.</param>
    /// <returns>The luck option.</returns>
    protected static IncreasableItemOption? LuckOptionOf(Item item)
        => item.Definition!.PossibleItemOptions.SelectMany(o => o.PossibleOptions).FirstOrDefault(o => o.OptionType == ItemOptionTypes.Luck);

    /// <summary>
    /// Gets the options of the additional damage, defense or recovery ("+4" to "+16" in season 2) which the item can have.
    /// </summary>
    /// <param name="item">The item.</param>
    /// <returns>The options with levels.</returns>
    protected static IReadOnlyList<IncreasableItemOption> AdditionalOptionsOf(Item item)
        => item.Definition!.PossibleItemOptions.SelectMany(o => o.PossibleOptions)
            .Where(o => o.OptionType == ItemOptionTypes.Option && o.LevelDependentOptions.Count > 0)
            .ToList();

    /// <summary>
    /// Gets the excellent options which the item can have and doesn't have yet.
    /// </summary>
    /// <param name="item">The item.</param>
    /// <returns>The missing excellent options.</returns>
    protected static IReadOnlyList<IncreasableItemOption> MissingExcellentOptionsOf(Item item)
        => item.Definition!.PossibleItemOptions.SelectMany(o => o.PossibleOptions)
            .Where(o => o.OptionType == ItemOptionTypes.Excellent && item.ItemOptions.All(link => !Equals(link.ItemOption, o)))
            .ToList();

    /// <summary>
    /// Gets the excellent wing options (of wings of the second and third level and capes) which the item can have and doesn't have yet.
    /// </summary>
    /// <param name="item">The item.</param>
    /// <returns>The missing wing options.</returns>
    protected static IReadOnlyList<IncreasableItemOption> MissingWingOptionsOf(Item item)
        => item.Definition!.PossibleItemOptions.SelectMany(o => o.PossibleOptions)
            .Where(o => o.OptionType == ItemOptionTypes.Wing && item.ItemOptions.All(link => !Equals(link.ItemOption, o)))
            .ToList();

    /// <summary>
    /// Gets the number of excellent options of the item.
    /// </summary>
    /// <param name="item">The item.</param>
    /// <returns>The number of excellent options.</returns>
    protected static int ExcellentOptionCountOf(Item item)
        => item.ItemOptions.Count(o => o.ItemOption?.OptionType == ItemOptionTypes.Excellent);

    /// <summary>
    /// Gets the ancient sets which the item can belong to.
    /// </summary>
    /// <param name="item">The item.</param>
    /// <returns>The ancient sets.</returns>
    protected static IReadOnlyList<ItemSetGroup> AncientSetsOf(Item item)
        => item.Definition!.PossibleItemSetGroups
            .Where(g => g.Options?.PossibleOptions.Any(o => o.OptionType == ItemOptionTypes.AncientOption) ?? false)
            .ToList();

    /// <summary>
    /// Gets the highest level of an option with levels.
    /// </summary>
    /// <param name="option">The option.</param>
    /// <returns>The highest level.</returns>
    protected static int HighestLevelOf(IncreasableItemOption option)
        => option.LevelDependentOptions.Max(o => o.Level);

    /// <summary>
    /// Adds an option to the item.
    /// </summary>
    /// <param name="item">The item.</param>
    /// <param name="option">The option.</param>
    /// <param name="level">The level of the option.</param>
    /// <param name="context">The persistence context.</param>
    protected static void AddOption(Item item, IncreasableItemOption option, int level, IContext context)
    {
        var link = context.CreateNew<ItemOptionLink>();
        link.ItemOption = option;
        link.Level = level;
        item.ItemOptions.Add(link);
    }

    /// <summary>
    /// Adds an excellent option, which the item doesn't have yet, by chance.
    /// </summary>
    /// <param name="item">The item.</param>
    /// <param name="context">The persistence context.</param>
    /// <returns><c>true</c>, if an option was added.</returns>
    protected static bool AddRandomExcellentOption(Item item, IContext context)
    {
        if (MissingExcellentOptionsOf(item).SelectRandom() is not { } option)
        {
            return false;
        }

        AddOption(item, option, 0, context);
        return true;
    }

    /// <summary>
    /// Adds an excellent wing option, which the item doesn't have yet, by chance.
    /// </summary>
    /// <param name="item">The item.</param>
    /// <param name="context">The persistence context.</param>
    /// <returns><c>true</c>, if an option was added.</returns>
    protected static bool AddRandomWingOption(Item item, IContext context)
    {
        if (MissingWingOptionsOf(item).SelectRandom() is not { } option)
        {
            return false;
        }

        AddOption(item, option, 0, context);
        return true;
    }

    /// <summary>
    /// Raises the additional option of the item by one level, or adds it with the first level. A wing gets the
    /// recovery of health as new option, if it can have it and <see cref="CustomJewelConfiguration.HealthRecoveryOnWings"/>
    /// is set; other items get a random one of their additional options.
    /// </summary>
    /// <param name="item">The item.</param>
    /// <param name="toHighestLevel">If set to <c>true</c>, the option gets its highest level at once.</param>
    /// <param name="context">The persistence context.</param>
    /// <returns><c>true</c>, if the option changed.</returns>
    protected bool RaiseAdditionalOption(Item item, bool toHighestLevel, IContext context)
    {
        if (item.ItemOptions.FirstOrDefault(o => o.ItemOption?.OptionType == ItemOptionTypes.Option) is { ItemOption: { } option } link)
        {
            var highest = HighestLevelOf(option);
            if (link.Level >= highest)
            {
                return false;
            }

            link.Level = toHighestLevel ? highest : link.Level + 1;
            return true;
        }

        var newOptions = AdditionalOptionsOf(item);
        var healthRecovery = item.IsWing() && this.EffectiveConfiguration.HealthRecoveryOnWings
            ? newOptions.FirstOrDefault(IsHealthRecovery)
            : null;
        if ((healthRecovery ?? newOptions.SelectRandom()) is not { } newOption)
        {
            return false;
        }

        // Level 1 is the base value of the option, which has no entry of its own in the level dependent options.
        AddOption(item, newOption, toHighestLevel ? HighestLevelOf(newOption) : 1, context);
        return true;
    }

    /// <summary>
    /// Determines whether the additional option of the item can be added or raised.
    /// </summary>
    /// <param name="item">The item.</param>
    /// <returns><c>true</c>, if it can.</returns>
    protected static bool CanRaiseAdditionalOption(Item item)
    {
        if (item.ItemOptions.FirstOrDefault(o => o.ItemOption?.OptionType == ItemOptionTypes.Option) is { ItemOption: { } option } link)
        {
            return link.Level < HighestLevelOf(option);
        }

        return AdditionalOptionsOf(item).Count > 0;
    }

    /// <summary>
    /// Gets the highest level the item can be raised to.
    /// </summary>
    /// <param name="item">The item.</param>
    /// <returns>The highest level.</returns>
    protected byte MaximumLevelOf(Item item)
    {
        var definitionMaximum = item.Definition!.MaximumItemLevel;
        return definitionMaximum > 0 ? Math.Min(definitionMaximum, this.EffectiveConfiguration.MaximumItemLevel) : this.EffectiveConfiguration.MaximumItemLevel;
    }

    private static bool IsHealthRecovery(IncreasableItemOption option)
        => option.PowerUpDefinition?.TargetAttribute == Stats.HealthRecoveryMultiplier
           || option.LevelDependentOptions.Any(o => o.PowerUpDefinition?.TargetAttribute == Stats.HealthRecoveryMultiplier);

    private bool IsTarget(Item item)
    {
        var configuration = this.EffectiveConfiguration;
        var group = item.Definition!.Group;
        if (item.IsWing())
        {
            return configuration.OnWings;
        }

        if (group <= LastWeaponGroup || group == ShieldGroup)
        {
            return configuration.OnWeapons;
        }

        return group is >= FirstArmorGroup and <= LastArmorGroup && configuration.OnArmors;
    }
}
