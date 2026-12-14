// <copyright file="DropImporter.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.VersionSeason2;

using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text.RegularExpressions;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.DataModel.Configuration.Items;

/// <summary>
/// Imports item drops from the files of a server in the "MuEmu" format, which is common to many servers:
/// the drops of the monsters ("ItemDrop.txt"), the items of the box of luck and its levels, and the item rewards of
/// blood castle, chaos castle and devil square ("EventItemBag" files).
/// </summary>
/// <remarks>
/// The imported drops replace the drops of this initialization for the same items, and the common jewel drop.
/// The drop rate of a line of "ItemDrop.txt" is per 1,000,000 kills, of the lowest account level.
/// Items which are unknown or inactive, and maps which don't exist or are inactive, are skipped.
/// The level and excellent options of an item of a bag are taken from its option rate tables ("ItemOptionRate.txt");
/// the other options are added randomly, as for any other drop.
/// </remarks>
internal static partial class DropImporter
{
    private const double ItemDropRateDivisor = 1_000_000;

    private const double BagRateDivisor = 10_000;

    private const byte BoxOfLuckGroup = 14;

    private const short BoxOfLuckNumber = 11;

    private const int ItemsPerGroup = 512;

    private const int LevelOptionTable = 0;

    private const int ExcellentOptionTable = 4;

    private static readonly string ResourcePrefix = typeof(DropImporter).Namespace + ".Drop.";

    /// <summary>
    /// The levels of the box of luck whose items are imported: box of luck, heart of love and the boxes of kundun +1 to +5.
    /// </summary>
    private static readonly byte[] BoxOfLuckLevels = [0, 3, 8, 9, 10, 11, 12];

    private static readonly (MiniGameType Type, string FileName, int Levels)[] MiniGameBags =
    [
        (MiniGameType.BloodCastle, "BloodCastle", 8),
        (MiniGameType.ChaosCastle, "ChaosCastle", 7),
        (MiniGameType.DevilSquare, "DevilSquare", 7),
    ];

    /// <summary>
    /// Imports the drops which are embedded into this assembly.
    /// </summary>
    /// <param name="context">The context.</param>
    /// <param name="gameConfiguration">The game configuration.</param>
    /// <returns>The number of imported drop groups of monsters, boxes and mini games.</returns>
    public static async ValueTask<(int Monsters, int Boxes, int MiniGames)> ImportEmbeddedFilesAsync(IContext context, GameConfiguration gameConfiguration)
    {
        var assembly = Assembly.GetExecutingAssembly();
        var optionRates = ParseOptionRates(ReadResource(assembly, "ItemOptionRate.txt") ?? string.Empty);

        var monsterDrops = ParseItemDrops(ReadResource(assembly, "ItemDrop.txt") ?? string.Empty)
            .Select(drop => (Drop: drop, Item: FindActiveItem(gameConfiguration, drop.ItemIndex)))
            .Where(tuple => tuple.Item is not null)
            .ToList();
        await RemoveReplacedDropGroupsAsync(context, gameConfiguration, monsterDrops.Select(t => (t.Item!, t.Drop.Level)).ToHashSet()).ConfigureAwait(false);
        var monsters = monsterDrops.Count(tuple => AddMonsterDrop(context, gameConfiguration, tuple.Drop, tuple.Item!));

        var boxes = 0;
        if (gameConfiguration.Items.FirstOrDefault(i => i.Group == BoxOfLuckGroup && i.Number == BoxOfLuckNumber) is { } boxOfLuck)
        {
            foreach (var level in BoxOfLuckLevels)
            {
                if (ReadResource(assembly, $"BoxOfLuck{level}.txt") is { } file
                    && ParseBag(file, optionRates, gameConfiguration) is { } bag)
                {
                    boxes += await ReplaceBoxDropsAsync(context, boxOfLuck, level, bag).ConfigureAwait(false);
                }
            }
        }

        var miniGames = 0;
        foreach (var (type, fileName, levels) in MiniGameBags)
        {
            for (var level = 1; level <= levels; level++)
            {
                var definition = gameConfiguration.MiniGameDefinitions.FirstOrDefault(m => m.Type == type && m.GameLevel == level);
                if (definition is not null
                    && ReadResource(assembly, $"{fileName}{level}.txt") is { } file
                    && ParseBag(file, optionRates, gameConfiguration) is { } bag)
                {
                    miniGames += await ReplaceMiniGameItemRewardsAsync(context, gameConfiguration, definition, bag).ConfigureAwait(false);
                }
            }
        }

        return (monsters, boxes, miniGames);
    }

    /// <summary>
    /// Parses the monster drops of a file in the format of "ItemDrop.txt".
    /// </summary>
    /// <param name="content">The content of the file.</param>
    /// <returns>The drops with a drop rate above 0.</returns>
    internal static IEnumerable<MonsterDrop> ParseItemDrops(string content)
    {
        foreach (var (columns, comment) in ReadLines(content))
        {
            // Index Level Grade Option0-6 Duration MapNumber MonsterClass MonsterLevelMin MonsterLevelMax DropRate_AL0-3
            if (columns.Length < 16 || !TryParseInt(columns[0], out var index) || !TryParseInt(columns[15], out var rate) || rate <= 0)
            {
                continue;
            }

            yield return new MonsterDrop(
                index,
                (byte)Math.Clamp(ParseIntOrDefault(columns[1]), 0, 15),
                ParseOptional(columns[11]),
                ParseOptional(columns[12]),
                ParseOptional(columns[13]),
                ParseOptional(columns[14]),
                rate / ItemDropRateDivisor,
                comment);
        }
    }

    /// <summary>
    /// Parses a bag of items, in the old format (sections 0 and 1) or in the new format (sections 3, 4 and the item lists).
    /// </summary>
    /// <param name="content">The content of the file.</param>
    /// <param name="optionRates">The option rate tables.</param>
    /// <param name="gameConfiguration">The game configuration, which contains the items.</param>
    /// <returns>The bag, or <c>null</c> if it contains no active item.</returns>
    internal static Bag? ParseBag(string content, OptionRates optionRates, GameConfiguration gameConfiguration)
    {
        var sections = ReadSections(content);
        Bag? bag = null;
        if (sections.TryGetValue(0, out var header) && header.FirstOrDefault() is { } headerLine && sections.TryGetValue(1, out var oldItems))
        {
            // "Name" DropZen ItemDropRate ItemDropCount SetItemDropRate ItemDropType Fireworks DropInventory
            var values = headerLine.Columns.SkipWhile(c => !c.EndsWith('"')).Skip(1).ToArray();
            var entries = oldItems.Select(line => ParseOldBagEntry(line.Columns, gameConfiguration)).OfType<BagEntry>().ToList();
            bag = new Bag(
                ParseIntOrDefault(values.ElementAtOrDefault(0)),
                ParseIntOrDefault(values.ElementAtOrDefault(2), 1),
                ParseIntOrDefault(values.ElementAtOrDefault(6)) == 1,
                [new BagSection(ParseIntOrDefault(values.ElementAtOrDefault(1)) / 100.0, 0, entries)]);
        }
        else if (sections.TryGetValue(3, out var dropRates) && sections.TryGetValue(4, out var sectionRows))
        {
            // Index DropRate DropInventory / Index Section SectionRate MoneyAmount OptionValue classes...
            var dropColumns = dropRates.FirstOrDefault().Columns ?? [];
            var dropChance = ParseIntOrDefault(dropColumns.ElementAtOrDefault(1), (int)BagRateDivisor) / BagRateDivisor;
            var bagSections = new List<BagSection>();
            foreach (var (columns, _) in sectionRows)
            {
                var sectionChance = dropChance * ParseIntOrDefault(columns.ElementAtOrDefault(2)) / BagRateDivisor;
                var money = ParseIntOrDefault(columns.ElementAtOrDefault(3));
                var entries = sections.TryGetValue(ParseIntOrDefault(columns.ElementAtOrDefault(1), -1), out var items)
                    ? items.Select(line => ParseNewBagEntry(line.Columns, optionRates, gameConfiguration)).OfType<BagEntry>().ToList()
                    : [];
                bagSections.Add(new BagSection(sectionChance, money, entries));
            }

            bag = new Bag(0, 1, ParseIntOrDefault(dropColumns.ElementAtOrDefault(2)) == 1, bagSections);
        }

        return bag is not null && bag.Sections.Any(s => s.Entries.Count > 0) ? bag : null;
    }

    /// <summary>
    /// Parses the option rate tables of a file in the format of "ItemOptionRate.txt".
    /// </summary>
    /// <param name="content">The content of the file.</param>
    /// <returns>The tables.</returns>
    internal static OptionRates ParseOptionRates(string content)
    {
        var tables = new Dictionary<(int Table, int Index), int[]>();
        foreach (var (table, lines) in ReadSections(content))
        {
            foreach (var (columns, _) in lines)
            {
                if (TryParseInt(columns[0], out var index))
                {
                    tables[(table, index)] = columns.Skip(1).Select(c => ParseIntOrDefault(c)).ToArray();
                }
            }
        }

        return new OptionRates(tables);
    }

    private static BagEntry? ParseOldBagEntry(string[] columns, GameConfiguration gameConfiguration)
    {
        // Section Type MinLevel MaxLevel Skill Luck Option Excellent
        if (columns.Length < 4
            || !TryParseInt(columns[0], out var group)
            || !TryParseInt(columns[1], out var number)
            || FindActiveItem(gameConfiguration, (group * ItemsPerGroup) + number) is not { } item)
        {
            return null;
        }

        var minimumLevel = (byte)Math.Clamp(ParseIntOrDefault(columns[2]), 0, 15);
        var maximumLevel = (byte)Math.Clamp(Math.Max(minimumLevel, ParseIntOrDefault(columns[3])), 0, 15);
        var excellent = Math.Clamp(ParseIntOrDefault(columns.ElementAtOrDefault(7)), 0, 6);
        return new BagEntry(item, minimumLevel, maximumLevel, excellent);
    }

    private static BagEntry? ParseNewBagEntry(string[] columns, OptionRates optionRates, GameConfiguration gameConfiguration)
    {
        // Index Level Grade Option0 (level) Option1 (skill) Option2 (luck) Option3 (option) Option4 (excellent) ...
        if (columns.Length < 8 || !TryParseInt(columns[0], out var index) || FindActiveItem(gameConfiguration, index) is not { } item)
        {
            return null;
        }

        var level = ParseIntOrDefault(columns[1]);
        var (minimumLevel, maximumLevel) = level > 0 ? (level, level) : optionRates.GetRange(LevelOptionTable, ParseIntOrDefault(columns[3]));
        // "*" takes the number of excellent options of the grade, e.g. the sections of the box of kundun +5
        // with one, two and three options. A number is the index of a rate table, of which the highest count is taken.
        int excellent;
        bool isExactCount;
        IReadOnlyList<(int Count, int Weight)>? excellentWeights = null;
        if (columns[7].Trim() == "*")
        {
            excellent = ParseIntOrDefault(columns[2]);
            isExactCount = true;
        }
        else
        {
            var excellentTableIndex = ParseIntOrDefault(columns[7]);
            var (minimumExcellent, maximumExcellent) = optionRates.GetRange(ExcellentOptionTable, excellentTableIndex);
            excellent = maximumExcellent;
            isExactCount = minimumExcellent == maximumExcellent;
            if (!isExactCount)
            {
                // E.g. the box of kundun table: 60% one option, 39% two and 1% three.
                excellentWeights = optionRates.GetWeights(ExcellentOptionTable, excellentTableIndex);
            }
        }

        return new BagEntry(item, (byte)Math.Clamp(minimumLevel, 0, 15), (byte)Math.Clamp(maximumLevel, 0, 15), Math.Clamp(excellent, 0, 6), isExactCount, excellentWeights);
    }

    private static ItemDefinition? FindActiveItem(GameConfiguration gameConfiguration, int index)
    {
        var group = index / ItemsPerGroup;
        var number = index % ItemsPerGroup;
        return gameConfiguration.Items.FirstOrDefault(i => i.Group == group && i.Number == number && i.IsActive);
    }

    private static async ValueTask RemoveReplacedDropGroupsAsync(IContext context, GameConfiguration gameConfiguration, HashSet<(ItemDefinition Item, byte Level)> importedItems)
    {
        var replaced = gameConfiguration.Maps
            .SelectMany(m => m.DropItemGroups)
            .Distinct()
            .Where(g => g.ItemType == SpecialItemType.Jewel
                        || (g.ItemType == SpecialItemType.None && g.PossibleItems.Any(i => importedItems.Contains((i, g.ItemLevel ?? 0)))))
            .ToList();
        foreach (var group in replaced)
        {
            foreach (var map in gameConfiguration.Maps)
            {
                map.DropItemGroups.Remove(group);
            }

            foreach (var monster in gameConfiguration.Monsters)
            {
                monster.DropItemGroups.Remove(group);
            }

            gameConfiguration.DropItemGroups.Remove(group);
            await context.DeleteAsync(group).ConfigureAwait(false);
        }
    }

    private static bool AddMonsterDrop(IContext context, GameConfiguration gameConfiguration, MonsterDrop drop, ItemDefinition item)
    {
        var maps = gameConfiguration.Maps.Where(m => m.IsActive && (drop.Map is null || m.Number == drop.Map)).ToList();
        MonsterDefinition? monster = null;
        if (drop.Monster is { } monsterNumber
            && (monster = gameConfiguration.Monsters.FirstOrDefault(m => m.Number == monsterNumber && m.IsActive)) is null)
        {
            return false;
        }

        if (maps.Count == 0)
        {
            return false;
        }

        var group = context.CreateNew<DropItemGroup>();
        group.Description = string.IsNullOrWhiteSpace(drop.Comment) ? item.Name : drop.Comment;
        group.Chance = drop.Chance;
        group.ItemLevel = drop.Level;
        group.Monster = monster;
        group.MinimumMonsterLevel = drop.MinimumMonsterLevel is { } min ? (byte)Math.Clamp(min, 0, byte.MaxValue) : null;
        group.MaximumMonsterLevel = drop.MaximumMonsterLevel is { } max ? (byte)Math.Clamp(max, 0, byte.MaxValue) : null;
        group.PossibleItems.Add(item);
        gameConfiguration.DropItemGroups.Add(group);
        foreach (var map in maps)
        {
            map.DropItemGroups.Add(group);
        }

        return true;
    }

    private static async ValueTask<int> ReplaceBoxDropsAsync(IContext context, ItemDefinition box, byte level, Bag bag)
    {
        foreach (var group in box.DropItems.Where(g => g.SourceItemLevel == level).ToList())
        {
            box.DropItems.Remove(group);
            await context.DeleteAsync(group).ConfigureAwait(false);
        }

        var count = 0;
        foreach (var (entries, chance) in GetWeightedEntries(bag))
        {
            var group = CreateItemDropItemGroup(context, entries, chance);
            group.SourceItemLevel = level;
            box.DropItems.Add(group);
            count++;
        }

        foreach (var section in bag.Sections.Where(s => s.Money > 0 && s.Chance > 0))
        {
            box.DropItems.Add(CreateMoneyGroup(context, level, section.Money, section.Chance));
            count++;
        }

        if (bag.Money > 0)
        {
            // The fallback, if no item drops.
            box.DropItems.Add(CreateMoneyGroup(context, level, bag.Money, 1.0));
            count++;
        }

        return count;
    }

    private static async ValueTask<int> ReplaceMiniGameItemRewardsAsync(IContext context, GameConfiguration gameConfiguration, MiniGameDefinition definition, Bag bag)
    {
        var oldRewards = definition.Rewards.Where(r => r.RewardType is MiniGameRewardType.Item or MiniGameRewardType.ItemDrop).ToList();
        var requiredSuccess = oldRewards.FirstOrDefault()?.RequiredSuccess;
        foreach (var reward in oldRewards)
        {
            definition.Rewards.Remove(reward);
            if (reward.ItemReward is { } oldGroup)
            {
                gameConfiguration.DropItemGroups.Remove(oldGroup);
                await context.DeleteAsync(oldGroup).ConfigureAwait(false);
            }

            await context.DeleteAsync(reward).ConfigureAwait(false);
        }

        var count = 0;
        // A drop item group of the game configuration has one item level, so a range of levels is split into its levels.
        var levelGroups = GetWeightedEntries(bag, byLevelOnly: true)
            .SelectMany(tuple => Enumerable.Range(tuple.Entries[0].MinimumLevel, tuple.Entries[0].MaximumLevel - tuple.Entries[0].MinimumLevel + 1)
                .Select(level => (tuple.Entries, Level: (byte)level, Chance: tuple.Chance / (tuple.Entries[0].MaximumLevel - tuple.Entries[0].MinimumLevel + 1))));
        foreach (var (entries, level, chance) in levelGroups)
        {
            var group = CreateDropItemGroup(context, entries, level, chance);
            gameConfiguration.DropItemGroups.Add(group);

            var reward = context.CreateNew<MiniGameReward>();
            reward.RewardType = bag.ToInventory ? MiniGameRewardType.Item : MiniGameRewardType.ItemDrop;
            reward.RewardAmount = bag.ItemCount;
            reward.ItemReward = group;
            if (requiredSuccess is { } success)
            {
                reward.RequiredSuccess = success;
            }
            else
            {
                // Devil square has no item reward of its own; the bag is for the best player.
                reward.Rank = 1;
            }

            definition.Rewards.Add(reward);
            count++;
        }

        return count;
    }

    /// <summary>
    /// Groups the entries of the bag by their item (or only by their options), with the chance of each group.
    /// </summary>
    private static IEnumerable<(IReadOnlyList<BagEntry> Entries, double Chance)> GetWeightedEntries(Bag bag, bool byLevelOnly = false)
    {
        foreach (var section in bag.Sections.Where(s => s.Entries.Count > 0 && s.Chance > 0))
        {
            var groups = section.Entries.GroupBy(e => (Item: byLevelOnly ? null : e.Item, e.MinimumLevel, e.MaximumLevel, e.ExcellentOptions, e.IsExactExcellentCount, e.ExcellentWeightsKey));
            foreach (var group in groups)
            {
                var entries = group.ToList();
                var chance = section.Chance * entries.Count / section.Entries.Count;
                if (entries[0].ExcellentWeights is not { Count: > 0 } weights)
                {
                    yield return (entries, chance);
                    continue;
                }

                // One group per number of excellent options, with the share of its rate.
                var totalWeight = weights.Sum(w => w.Weight);
                foreach (var (count, weight) in weights)
                {
                    var variant = entries.Select(e => e with { ExcellentOptions = count, IsExactExcellentCount = true, ExcellentWeights = null }).ToList();
                    yield return (variant, chance * weight / totalWeight);
                }
            }
        }
    }

    private static ItemDropItemGroup CreateItemDropItemGroup(IContext context, IReadOnlyList<BagEntry> entries, double chance)
    {
        var first = entries[0];
        var group = context.CreateNew<ItemDropItemGroup>();
        group.Chance = Math.Min(chance, 1.0);
        group.MinimumLevel = first.MinimumLevel;
        group.MaximumLevel = first.MaximumLevel;
        group.ItemType = first.ExcellentOptions > 0 ? SpecialItemType.Excellent : SpecialItemType.RandomItem;
        if (first.ExcellentOptions > 0)
        {
            group.ExcellentOptionsMaximumOptionsPerItem = first.ExcellentOptions;
            if (first.IsExactExcellentCount)
            {
                // Each option after the first one is added for sure, so the item gets exactly this number.
                group.ExcellentOptionsAddChance = 1.0f;
            }
        }

        foreach (var item in entries.Select(e => e.Item).Distinct())
        {
            group.PossibleItems.Add(item);
        }

        group.Description = string.Join(", ", group.PossibleItems.Take(3).Select(i => i.Name.ValueInNeutralLanguage))
                            + (group.PossibleItems.Count > 3 ? ", ..." : string.Empty)
                            + (first.MaximumLevel > 0 ? $" +{first.MinimumLevel}~{first.MaximumLevel}" : string.Empty);
        return group;
    }

    private static DropItemGroup CreateDropItemGroup(IContext context, IReadOnlyList<BagEntry> entries, byte level, double chance)
    {
        var excellentOptions = entries[0].ExcellentOptions;
        var group = context.CreateNew<DropItemGroup>();
        group.Chance = Math.Min(chance, 1.0);
        group.ItemLevel = level;
        group.ItemType = excellentOptions > 0 ? SpecialItemType.Excellent : SpecialItemType.None;
        if (excellentOptions > 0)
        {
            group.ExcellentOptionsMaximumOptionsPerItem = excellentOptions;
            if (entries[0].IsExactExcellentCount)
            {
                // Each option after the first one is added for sure, so the item gets exactly this number.
                group.ExcellentOptionsAddChance = 1.0f;
            }
        }

        foreach (var item in entries.Select(e => e.Item).Distinct())
        {
            group.PossibleItems.Add(item);
        }

        group.Description = string.Join(", ", group.PossibleItems.Take(3).Select(i => i.Name.ValueInNeutralLanguage))
                            + (group.PossibleItems.Count > 3 ? ", ..." : string.Empty)
                            + (level > 0 ? $" +{level}" : string.Empty);
        return group;
    }

    private static ItemDropItemGroup CreateMoneyGroup(IContext context, byte sourceItemLevel, int money, double chance)
    {
        var group = context.CreateNew<ItemDropItemGroup>();
        group.ItemType = SpecialItemType.Money;
        group.MoneyAmount = money;
        group.SourceItemLevel = sourceItemLevel;
        group.Chance = chance;
        group.Description = $"{money} Zen";
        return group;
    }

    private static Dictionary<int, List<(string[] Columns, string Comment)>> ReadSections(string content)
    {
        var sections = new Dictionary<int, List<(string[] Columns, string Comment)>>();
        List<(string[] Columns, string Comment)>? current = null;
        foreach (var line in ReadLines(content))
        {
            if (current is null)
            {
                if (line.Columns.Length == 1 && TryParseInt(line.Columns[0], out var section))
                {
                    current = [];
                    sections[section] = current;
                }
            }
            else if (line.Columns[0].Equals("end", StringComparison.OrdinalIgnoreCase))
            {
                current = null;
            }
            else
            {
                current.Add(line);
            }
        }

        return sections;
    }

    private static IEnumerable<(string[] Columns, string Comment)> ReadLines(string content)
    {
        using var reader = new StringReader(content);
        while (reader.ReadLine() is { } line)
        {
            var commentStart = line.IndexOf("//", StringComparison.Ordinal);
            var comment = commentStart >= 0 ? line[(commentStart + 2)..].Trim() : string.Empty;
            var data = commentStart >= 0 ? line[..commentStart] : line;

            // "end" can be glued to a comment or the next line's content, e.g. "end=====".
            if (data.TrimStart().StartsWith("end", StringComparison.OrdinalIgnoreCase))
            {
                yield return (["end"], string.Empty);
                continue;
            }

            var columns = WhitespaceRegex().Split(data.Trim());
            if (columns.Length > 0 && columns[0].Length > 0)
            {
                yield return (columns, comment);
            }
        }
    }

    private static bool TryParseInt(string? value, out int result) =>
        int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out result);

    private static int ParseIntOrDefault(string? value, int defaultValue = 0) =>
        TryParseInt(value, out var result) ? result : defaultValue;

    private static int? ParseOptional(string value) =>
        TryParseInt(value, out var result) ? result : null;

    private static string? ReadResource(Assembly assembly, string fileName)
    {
        using var stream = assembly.GetManifestResourceStream(ResourcePrefix + fileName);
        if (stream is null)
        {
            return null;
        }

        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }

    [GeneratedRegex(@"\s+")]
    private static partial Regex WhitespaceRegex();

    /// <summary>
    /// A drop of a monster.
    /// </summary>
    /// <param name="ItemIndex">The index of the item: group * 512 + number.</param>
    /// <param name="Level">The level of the item.</param>
    /// <param name="Map">The number of the map; <c>null</c> for every map.</param>
    /// <param name="Monster">The number of the monster; <c>null</c> for every monster.</param>
    /// <param name="MinimumMonsterLevel">The minimum level of the monster.</param>
    /// <param name="MaximumMonsterLevel">The maximum level of the monster.</param>
    /// <param name="Chance">The chance of the drop, between 0 and 1.</param>
    /// <param name="Comment">The comment of the line.</param>
    internal sealed record MonsterDrop(int ItemIndex, byte Level, int? Map, int? Monster, int? MinimumMonsterLevel, int? MaximumMonsterLevel, double Chance, string Comment);

    /// <summary>
    /// An item of a bag.
    /// </summary>
    /// <param name="Item">The item.</param>
    /// <param name="MinimumLevel">The minimum level.</param>
    /// <param name="MaximumLevel">The maximum level.</param>
    /// <param name="ExcellentOptions">The maximum number of excellent options; 0 for an item which isn't excellent.</param>
    /// <param name="IsExactExcellentCount">Whether the item gets exactly <paramref name="ExcellentOptions"/> excellent options.</param>
    /// <param name="ExcellentWeights">The rates of the numbers of excellent options, if they are drawn by rates.</param>
    internal sealed record BagEntry(ItemDefinition Item, byte MinimumLevel, byte MaximumLevel, int ExcellentOptions, bool IsExactExcellentCount = false, IReadOnlyList<(int Count, int Weight)>? ExcellentWeights = null)
    {
        /// <summary>
        /// Gets a key of the <see cref="ExcellentWeights"/>, to group entries with the same rates.
        /// </summary>
        public string ExcellentWeightsKey => this.ExcellentWeights is null ? string.Empty : string.Join(",", this.ExcellentWeights);
    }

    /// <summary>
    /// A part of a bag, from which one item drops with a chance.
    /// </summary>
    /// <param name="Chance">The chance that an item of this section drops, between 0 and 1.</param>
    /// <param name="Money">The money which drops instead of an item; 0 for items.</param>
    /// <param name="Entries">The items, each with the same chance; an item can be repeated to increase its chance.</param>
    internal sealed record BagSection(double Chance, int Money, IReadOnlyList<BagEntry> Entries);

    /// <summary>
    /// A bag of items.
    /// </summary>
    /// <param name="Money">The money which drops, if no item drops.</param>
    /// <param name="ItemCount">The number of items which drop.</param>
    /// <param name="ToInventory">Whether the items are put into the inventory instead of being dropped.</param>
    /// <param name="Sections">The sections.</param>
    internal sealed record Bag(int Money, int ItemCount, bool ToInventory, IReadOnlyList<BagSection> Sections);

    /// <summary>
    /// The option rate tables, by the number of the table and the index of the rates.
    /// </summary>
    /// <param name="Tables">The rates of each table and index.</param>
    internal sealed record OptionRates(IReadOnlyDictionary<(int Table, int Index), int[]> Tables)
    {
        /// <summary>
        /// Gets the values which have a rate above 0, with their rate, e.g. the numbers of excellent options.
        /// </summary>
        /// <param name="table">The table.</param>
        /// <param name="index">The index of the rates.</param>
        /// <returns>The values with a rate above 0 and their rate.</returns>
        public IReadOnlyList<(int Value, int Weight)> GetWeights(int table, int index)
        {
            if (!this.Tables.TryGetValue((table, index), out var rates))
            {
                return [];
            }

            return rates.Select((rate, value) => (Value: value, Weight: rate)).Where(r => r.Weight > 0).ToList();
        }

        /// <summary>
        /// Gets the range of the values which have a rate above 0, e.g. the levels of a level table.
        /// </summary>
        /// <param name="table">The table.</param>
        /// <param name="index">The index of the rates.</param>
        /// <returns>The lowest and the highest value with a rate above 0.</returns>
        public (int Minimum, int Maximum) GetRange(int table, int index)
        {
            if (!this.Tables.TryGetValue((table, index), out var rates) || !rates.Any(r => r > 0))
            {
                return (0, 0);
            }

            return (Array.FindIndex(rates, r => r > 0), Array.FindLastIndex(rates, r => r > 0));
        }
    }
}
