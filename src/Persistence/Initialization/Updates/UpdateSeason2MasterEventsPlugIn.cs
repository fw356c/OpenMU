// <copyright file="UpdateSeason2MasterEventsPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Updates;

using System.Runtime.InteropServices;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.DataModel.Configuration.Items;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// Removes the events of the master level from a Season 2 database: Blood Castle 8, Devil Square 7 and Chaos Castle 7,
/// with their maps and monsters, and their tickets from the merchants and the event rewards.
/// </summary>
/// <remarks>
/// Version 1 activated these events, because the client requested them for every character of the third class.
/// They are no content of Season 2, though, and on a reset server a character of the third class can have any level,
/// while these events are meant for the level 400. Since version 2, a character of the third class enters the
/// brackets of the normal events by its level, like a character of the second class, and the client requests them so.
/// </remarks>
[PlugIn]
[Display(Name = PlugInName, Description = PlugInDescription)]
[Guid("8E2B5C71-4A9D-4F36-B1E8-27C9D04A6F53")]
public class UpdateSeason2MasterEventsPlugIn : UpdatePlugInBase
{
    /// <summary>
    /// The plug-in name.
    /// </summary>
    internal const string PlugInName = "Update Season 2: no events of the master level";

    /// <summary>
    /// The plug-in description.
    /// </summary>
    internal const string PlugInDescription = "This update deactivates Blood Castle 8, Devil Square 7 and Chaos Castle 7 with their maps and monsters, and removes their tickets (Invisibility Cloak +8, Devil's Invitation +7) from the merchants and the event rewards, and the items of these tickets (Scroll of Archangel +8, Blood Bone +8, Devil's Eye +7, Devil's Key +7) from the drops of the monsters. Characters of the third class enter the normal events by their level.";

    /// <summary>
    /// Gets the events of the master level, by their type and level.
    /// </summary>
    internal static IReadOnlyList<(MiniGameType Type, byte Level)> MasterEvents { get; } =
    [
        (MiniGameType.BloodCastle, 8),
        (MiniGameType.DevilSquare, 7),
        (MiniGameType.ChaosCastle, 7),
    ];

    /// <summary>
    /// Gets the items which the chaos machine combines into the tickets of the <see cref="MasterEvents"/>, with their
    /// level: Scroll of Archangel +8 and Blood Bone +8 (Invisibility Cloak +8), Devil's Eye +7 and Devil's Key +7
    /// (Devil's Invitation +7). The monsters don't drop them anymore.
    /// </summary>
    internal static IReadOnlyList<(byte Group, short Number, byte Level)> MasterTicketIngredients { get; } =
    [
        (13, 16, 8),
        (13, 17, 8),
        (14, 17, 7),
        (14, 18, 7),
    ];

    /// <inheritdoc />
    public override string Name => PlugInName;

    /// <inheritdoc />
    public override string Description => PlugInDescription;

    /// <inheritdoc />
    public override string DataInitializationKey => VersionSeason2.DataInitialization.Id;

    /// <inheritdoc />
    public override bool IsMandatory => true;

    /// <inheritdoc />
    public override int Version => 2;

    /// <inheritdoc />
    public override DateTime CreatedAt => new(2026, 12, 27, 18, 0, 0, DateTimeKind.Utc);

    /// <inheritdoc />
    public override DateTime UpdatedAt => new(2026, 12, 27, 22, 0, 0, DateTimeKind.Utc);

    /// <summary>
    /// Determines whether the definition is one of the <see cref="MasterEvents"/>.
    /// </summary>
    /// <param name="definition">The mini game definition.</param>
    /// <returns><c>true</c>, if the definition is one of the events of the master level.</returns>
    internal static bool IsMasterEvent(MiniGameDefinition definition)
        => MasterEvents.Contains((definition.Type, (byte)definition.GameLevel));

    /// <summary>
    /// Deactivates the <see cref="MasterEvents"/>, and the maps and monsters of later versions which only they use.
    /// </summary>
    /// <param name="gameConfiguration">The game configuration.</param>
    internal static void DeactivateMasterEvents(GameConfiguration gameConfiguration)
    {
        var masterEvents = gameConfiguration.MiniGameDefinitions.Where(IsMasterEvent).ToList();
        masterEvents.ForEach(definition => definition.IsActive = false);

        var activeEvents = gameConfiguration.MiniGameDefinitions.Where(definition => definition.IsActive).ToList();
        var usedMaps = activeEvents.Select(definition => definition.Entrance?.Map).OfType<GameMapDefinition>().ToHashSet();
        foreach (var map in masterEvents.Select(definition => definition.Entrance?.Map).OfType<GameMapDefinition>())
        {
            if (map.IntroducedIn > GameVersion.Season2 && !usedMaps.Contains(map))
            {
                map.IsActive = false;
            }
        }

        var usedMonsters = gameConfiguration.Maps.Where(map => map.IsActive)
            .SelectMany(map => map.MonsterSpawns.Select(spawn => spawn.MonsterDefinition))
            .Concat(activeEvents.SelectMany(GetEventMonsters))
            .OfType<MonsterDefinition>()
            .ToHashSet();
        var masterEventMonsters = masterEvents
            .SelectMany(definition => (definition.Entrance?.Map?.MonsterSpawns.Select(spawn => spawn.MonsterDefinition) ?? []).Concat(GetEventMonsters(definition)))
            .OfType<MonsterDefinition>();
        foreach (var monster in masterEventMonsters)
        {
            if (monster.IntroducedIn > GameVersion.Season2 && !usedMonsters.Contains(monster))
            {
                monster.IsActive = false;
            }
        }
    }

    /// <summary>
    /// Gets the tickets of the <see cref="MasterEvents"/>, which no active event takes: the item and its level.
    /// </summary>
    /// <param name="gameConfiguration">The game configuration.</param>
    /// <returns>The tickets which are only good for the events of the master level.</returns>
    internal static HashSet<(ItemDefinition Item, byte Level)> GetMasterTickets(GameConfiguration gameConfiguration)
    {
        var activeTickets = gameConfiguration.MiniGameDefinitions
            .Where(definition => definition.IsActive && definition.TicketItem is not null)
            .Select(definition => (definition.TicketItem!, (byte)definition.TicketItemLevel))
            .ToHashSet();
        return gameConfiguration.MiniGameDefinitions
            .Where(definition => IsMasterEvent(definition) && definition.TicketItem is not null)
            .Select(definition => (definition.TicketItem!, (byte)definition.TicketItemLevel))
            .Where(ticket => !activeTickets.Contains(ticket))
            .ToHashSet();
    }

    /// <summary>
    /// Removes the <see cref="MasterEvents"/>: deactivates them, and removes their tickets from the merchants and the
    /// event rewards, and their ingredients from the drops of the monsters.
    /// </summary>
    /// <param name="context">The context.</param>
    /// <param name="gameConfiguration">The game configuration.</param>
    /// <returns>The task.</returns>
    internal static async ValueTask RemoveMasterEventsAsync(IContext context, GameConfiguration gameConfiguration)
    {
        DeactivateMasterEvents(gameConfiguration);
        var masterTickets = GetMasterTickets(gameConfiguration);
        await RemoveFromMerchantsAsync(context, gameConfiguration, masterTickets).ConfigureAwait(false);
        LowerEventRewards(gameConfiguration, masterTickets);
        await RemoveIngredientDropsAsync(context, gameConfiguration).ConfigureAwait(false);
    }

    /// <inheritdoc />
    protected override ValueTask ApplyAsync(IContext context, GameConfiguration gameConfiguration)
        => RemoveMasterEventsAsync(context, gameConfiguration);

    private static IEnumerable<MonsterDefinition?> GetEventMonsters(MiniGameDefinition definition)
        => definition.ChangeEvents.SelectMany(changeEvent => new[] { changeEvent.TargetDefinition, changeEvent.SpawnArea?.MonsterDefinition });

    private static async ValueTask RemoveFromMerchantsAsync(IContext context, GameConfiguration gameConfiguration, HashSet<(ItemDefinition Item, byte Level)> tickets)
    {
        foreach (var store in gameConfiguration.Monsters.Select(monster => monster.MerchantStore).OfType<DataModel.Entities.ItemStorage>())
        {
            foreach (var item in store.Items.Where(item => item.Definition is { } definition && tickets.Contains((definition, item.Level))).ToList())
            {
                store.Items.Remove(item);
                await context.DeleteAsync(item).ConfigureAwait(false);
            }
        }
    }

    /// <summary>
    /// The reward of an event which gives such a ticket gives the highest level of it which an active event takes,
    /// e.g. the Devil's Invitation +6 instead of +7.
    /// </summary>
    private static void LowerEventRewards(GameConfiguration gameConfiguration, HashSet<(ItemDefinition Item, byte Level)> tickets)
    {
        var groups = gameConfiguration.MiniGameDefinitions
            .SelectMany(definition => definition.Rewards)
            .Select(reward => reward.ItemReward)
            .OfType<DropItemGroup>()
            .Where(group => group.ItemLevel is { } level && group.PossibleItems.Count > 0 && group.PossibleItems.All(item => tickets.Contains((item, level))));
        foreach (var group in groups.ToList())
        {
            var item = group.PossibleItems.First();
            var highestActiveLevel = gameConfiguration.MiniGameDefinitions
                .Where(definition => definition.IsActive && Equals(definition.TicketItem, item) && definition.TicketItemLevel < group.ItemLevel)
                .Select(definition => (byte?)definition.TicketItemLevel)
                .Max();
            if (highestActiveLevel is { } level)
            {
                group.ItemLevel = level;
            }
        }
    }

    /// <summary>
    /// Removes the drops of the <see cref="MasterTicketIngredients"/>. The drop of the next lower level of such an item
    /// takes the monster levels of the removed drop, e.g. the monsters of the levels 102 to 150 drop the Scroll of
    /// Archangel +7 instead of +8.
    /// </summary>
    private static async ValueTask RemoveIngredientDropsAsync(IContext context, GameConfiguration gameConfiguration)
    {
        foreach (var (group, number, level) in MasterTicketIngredients)
        {
            if (gameConfiguration.Items.FirstOrDefault(item => item.Group == group && item.Number == number) is not { } item)
            {
                continue;
            }

            var dropGroups = gameConfiguration.DropItemGroups
                .Where(dropGroup => dropGroup.ItemType == SpecialItemType.None && dropGroup.PossibleItems.Count == 1 && dropGroup.PossibleItems.Contains(item))
                .ToList();
            foreach (var removed in dropGroups.Where(dropGroup => dropGroup.ItemLevel >= level))
            {
                var lower = dropGroups
                    .Where(dropGroup => dropGroup.ItemLevel == level - 1 && Equals(dropGroup.Monster, removed.Monster))
                    .ToList();
                foreach (var lowerGroup in lower.Where(lowerGroup => lowerGroup.MaximumMonsterLevel is not null))
                {
                    lowerGroup.MaximumMonsterLevel = removed.MaximumMonsterLevel is { } maximum
                        ? Math.Max(lowerGroup.MaximumMonsterLevel!.Value, maximum)
                        : null;
                }

                foreach (var map in gameConfiguration.Maps)
                {
                    map.DropItemGroups.Remove(removed);
                }

                foreach (var monster in gameConfiguration.Monsters)
                {
                    monster.DropItemGroups.Remove(removed);
                }

                gameConfiguration.DropItemGroups.Remove(removed);
                await context.DeleteAsync(removed).ConfigureAwait(false);
            }
        }
    }
}
