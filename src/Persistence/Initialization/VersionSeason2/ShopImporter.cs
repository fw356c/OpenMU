// <copyright file="ShopImporter.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.VersionSeason2;

using System.Globalization;
using System.IO;
using System.Reflection;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.DataModel.Configuration.Items;
using MUnique.OpenMU.DataModel.Entities;

/// <summary>
/// Imports the items which the NPCs sell from text files in the shop format, which is common to many servers,
/// and replaces the merchant stores of the NPCs with them.
/// </summary>
/// <remarks>
/// The file "ShopManager.txt" assigns a shop index to an NPC ("index npc map x y"). The file of a shop, named by its
/// index with three digits, has one item per line: "group number level durability skill luck option ...". Further
/// columns, like excellent options, are ignored. A durability of 0 is the durability of the item definition.
/// The items are placed into the store in the order of the file, each at the first free place.
/// Items which are unknown or inactive are skipped, and an NPC keeps its store if its shop has no item.
/// </remarks>
internal static class ShopImporter
{
    private const int StoreColumns = 8;

    private const int StoreRows = 15;

    private static readonly string ResourcePrefix = typeof(ShopImporter).Namespace + ".Shop.";

    /// <summary>
    /// Imports the shops which are embedded into this assembly.
    /// </summary>
    /// <param name="context">The context.</param>
    /// <param name="gameConfiguration">The game configuration.</param>
    /// <returns>The number of imported stores.</returns>
    public static async ValueTask<int> ImportEmbeddedFilesAsync(IContext context, GameConfiguration gameConfiguration)
    {
        var assembly = Assembly.GetExecutingAssembly();
        var shops = ParseShopManager(ReadResource(assembly, "ShopManager.txt") ?? string.Empty);
        var count = 0;
        foreach (var (index, npcNumber) in shops)
        {
            if (ReadResource(assembly, $"{index:000}.txt") is not { } file
                || gameConfiguration.Monsters.FirstOrDefault(m => m.Number == npcNumber && m.IsActive) is not { } npc)
            {
                continue;
            }

            var entries = ParseShop(new StringReader(file)).ToList();
            var items = CreateItems(context, gameConfiguration, entries);
            if (items.Count == 0)
            {
                continue;
            }

            // An NPC which has a store keeps it with the new items: deleting the store deletes the NPC itself in the
            // database (the NPC's reference to its store cascades), and with it its spawns.
            if (npc.MerchantStore is { } store)
            {
                foreach (var item in store.Items.ToList())
                {
                    store.Items.Remove(item);
                    await context.DeleteAsync(item).ConfigureAwait(false);
                }
            }
            else
            {
                store = context.CreateNew<ItemStorage>();
                store.SetGuid(npc.Number);
                npc.MerchantStore = store;
            }

            foreach (var item in items)
            {
                store.Items.Add(item);
            }

            count++;
        }

        return count;
    }

    /// <summary>
    /// Parses the shop manager file.
    /// </summary>
    /// <param name="content">The content of the file.</param>
    /// <returns>The shop indexes with the numbers of their NPCs.</returns>
    public static IEnumerable<(int Index, short NpcNumber)> ParseShopManager(string content)
    {
        foreach (var tokens in GetLines(new StringReader(content)))
        {
            if (tokens.Length >= 2
                && int.TryParse(tokens[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out var index)
                && short.TryParse(tokens[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out var npc))
            {
                yield return (index, npc);
            }
        }
    }

    /// <summary>
    /// Parses the items of a shop file.
    /// </summary>
    /// <param name="reader">The reader of the file.</param>
    /// <returns>The items.</returns>
    public static IEnumerable<Entry> ParseShop(TextReader reader)
    {
        foreach (var tokens in GetLines(reader))
        {
            if (tokens.Length < 7)
            {
                continue;
            }

            var numbers = new int[7];
            if (Enumerable.Range(0, 7).All(i => int.TryParse(tokens[i], NumberStyles.Integer, CultureInfo.InvariantCulture, out numbers[i])))
            {
                yield return new Entry((byte)numbers[0], (short)numbers[1], (byte)numbers[2], numbers[3], numbers[4] != 0, numbers[5] != 0, (byte)numbers[6]);
            }
        }
    }

    private static List<Item> CreateItems(IContext context, GameConfiguration gameConfiguration, IEnumerable<Entry> entries)
    {
        var occupied = new bool[StoreColumns, StoreRows];
        var items = new List<Item>();
        foreach (var entry in entries)
        {
            if (gameConfiguration.Items.FirstOrDefault(d => d.Group == entry.Group && d.Number == entry.Number && d.IsActive) is not { } definition
                || FindFreeSlot(occupied, definition.Width, definition.Height) is not { } slot)
            {
                continue;
            }

            var item = context.CreateNew<Item>();
            item.Definition = definition;
            item.ItemSlot = slot;
            item.Level = Math.Min(entry.Level, definition.MaximumItemLevel);
            item.Durability = entry.Durability > 0 && entry.Durability <= definition.Durability ? entry.Durability : definition.Durability;
            item.HasSkill = entry.Skill && definition.Skill is not null;
            AddOption(context, item, ItemOptionTypes.Luck, entry.Luck ? (byte)1 : (byte)0);
            AddOption(context, item, ItemOptionTypes.Option, entry.OptionLevel);
            items.Add(item);
        }

        return items;
    }

    private static void AddOption(IContext context, Item item, ItemOptionType optionType, byte level)
    {
        if (level == 0
            || item.Definition!.PossibleItemOptions.SelectMany(o => o.PossibleOptions).FirstOrDefault(o => o.OptionType == optionType) is not { } option)
        {
            return;
        }

        var link = context.CreateNew<ItemOptionLink>();
        link.ItemOption = option;
        link.Level = optionType == ItemOptionTypes.Luck ? 0 : Math.Min(level, option.LevelDependentOptions.Count == 0 ? level : option.LevelDependentOptions.Max(o => o.Level));
        item.ItemOptions.Add(link);
    }

    private static byte? FindFreeSlot(bool[,] occupied, byte width, byte height)
    {
        for (var y = 0; y + height <= StoreRows; y++)
        {
            for (var x = 0; x + width <= StoreColumns; x++)
            {
                if (IsFree(occupied, x, y, width, height))
                {
                    for (var dy = 0; dy < height; dy++)
                    {
                        for (var dx = 0; dx < width; dx++)
                        {
                            occupied[x + dx, y + dy] = true;
                        }
                    }

                    return (byte)((y * StoreColumns) + x);
                }
            }
        }

        return null;
    }

    private static bool IsFree(bool[,] occupied, int x, int y, int width, int height)
    {
        for (var dy = 0; dy < height; dy++)
        {
            for (var dx = 0; dx < width; dx++)
            {
                if (occupied[x + dx, y + dy])
                {
                    return false;
                }
            }
        }

        return true;
    }

    private static IEnumerable<string[]> GetLines(TextReader reader)
    {
        while (reader.ReadLine() is { } line)
        {
            var commentIndex = line.IndexOf("//", StringComparison.Ordinal);
            var tokens = (commentIndex >= 0 ? line[..commentIndex] : line).Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
            if (tokens.Length > 0)
            {
                yield return tokens;
            }
        }
    }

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

    /// <summary>
    /// An item of a shop file.
    /// </summary>
    /// <param name="Group">The group of the item.</param>
    /// <param name="Number">The number of the item.</param>
    /// <param name="Level">The level of the item.</param>
    /// <param name="Durability">The durability; 0 for the durability of the item definition.</param>
    /// <param name="Skill">If set to <c>true</c>, the item has its skill.</param>
    /// <param name="Luck">If set to <c>true</c>, the item has luck.</param>
    /// <param name="OptionLevel">The level of the additional option.</param>
    public sealed record Entry(byte Group, short Number, byte Level, int Durability, bool Skill, bool Luck, byte OptionLevel);
}
