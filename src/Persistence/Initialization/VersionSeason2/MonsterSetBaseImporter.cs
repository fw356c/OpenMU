// <copyright file="MonsterSetBaseImporter.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.VersionSeason2;

using System.Globalization;
using System.IO;
using System.Reflection;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.Persistence.Initialization.Updates;

/// <summary>
/// Imports the NPCs and monster spots of a map from a text file in the MonsterSetBase format,
/// which is common to many servers, and replaces the automatic and wandering spawns of the map with them.
/// </summary>
/// <remarks>
/// A file has sections, each starting with its type in a line and ending with "end"; comments start with "//".
/// Type 0 (NPC) and type 2 (single monster) have "monster map range x y direction" per line,
/// type 1 (multiple monsters) "monster map range x1 y1 x2 y2 direction quantity".
/// The range spreads a monster around its position, the direction -1 is random.
/// Other types, e.g. 4 for event monsters, are ignored, as well as monsters which are unknown or inactive.
/// Spawns of events, e.g. invasions, stay, and monsters which spawn in an event of the map aren't imported again.
/// </remarks>
internal static class MonsterSetBaseImporter
{
    /// <summary>
    /// The first spawn number of the imported spawns, for their ids, so that they don't collide with the original ones.
    /// </summary>
    private const short FirstSpawnNumber = 10000;

    private static readonly string ResourcePrefix = typeof(MonsterSetBaseImporter).Namespace + ".MonsterSetBase.";

    /// <summary>
    /// Imports the files of all maps which are embedded into this assembly.
    /// </summary>
    /// <param name="context">The context.</param>
    /// <param name="gameConfiguration">The game configuration.</param>
    /// <returns>The number of imported spawns.</returns>
    public static async ValueTask<int> ImportEmbeddedFilesAsync(IContext context, GameConfiguration gameConfiguration)
    {
        var assembly = Assembly.GetExecutingAssembly();
        var count = 0;
        foreach (var resourceName in assembly.GetManifestResourceNames().Where(n => n.StartsWith(ResourcePrefix, StringComparison.Ordinal)).Order())
        {
            await using var stream = assembly.GetManifestResourceStream(resourceName)!;
            using var reader = new StreamReader(stream);
            count += await ImportAsync(context, gameConfiguration, Parse(reader)).ConfigureAwait(false);
        }

        return count;
    }

    /// <summary>
    /// Parses the entries of a file.
    /// </summary>
    /// <param name="reader">The reader of the file.</param>
    /// <returns>The entries of the sections of the types 0, 1 and 2.</returns>
    public static IEnumerable<Entry> Parse(TextReader reader)
    {
        int? sectionType = null;
        while (reader.ReadLine() is { } line)
        {
            var commentIndex = line.IndexOf("//", StringComparison.Ordinal);
            var tokens = (commentIndex >= 0 ? line[..commentIndex] : line).Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
            if (tokens.Length == 0)
            {
                continue;
            }

            if (sectionType is null)
            {
                if (tokens.Length == 1 && int.TryParse(tokens[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out var type))
                {
                    sectionType = type;
                }

                continue;
            }

            if (tokens.Length == 1 && tokens[0].Equals("end", StringComparison.OrdinalIgnoreCase))
            {
                sectionType = null;
                continue;
            }

            if (ParseEntry(sectionType.Value, tokens) is { } entry)
            {
                yield return entry;
            }
        }
    }

    /// <summary>
    /// Replaces the automatic and wandering spawns of the maps of the entries by the entries.
    /// </summary>
    /// <param name="context">The context.</param>
    /// <param name="gameConfiguration">The game configuration.</param>
    /// <param name="entries">The entries.</param>
    /// <returns>The number of imported spawns.</returns>
    public static async ValueTask<int> ImportAsync(IContext context, GameConfiguration gameConfiguration, IEnumerable<Entry> entries)
    {
        var count = 0;
        var wanderingMonsters = gameConfiguration.Maps
            .SelectMany(m => m.MonsterSpawns)
            .Where(s => s.SpawnTrigger == SpawnTrigger.Wandering)
            .Select(s => s.MonsterDefinition)
            .ToHashSet();
        foreach (var mapEntries in entries.GroupBy(e => e.Map))
        {
            if (gameConfiguration.Maps.FirstOrDefault(m => m.Number == mapEntries.Key && m.IsActive) is not { } map)
            {
                continue;
            }

            var eventMonsters = map.MonsterSpawns
                .Where(s => !IsReplaced(s))
                .Select(s => s.MonsterDefinition)
                .ToHashSet();
            foreach (var spawn in map.MonsterSpawns.Where(IsReplaced).ToList())
            {
                map.MonsterSpawns.Remove(spawn);
                await context.DeleteAsync(spawn).ConfigureAwait(false);
            }

            var spawnNumber = FirstSpawnNumber;
            foreach (var entry in mapEntries)
            {
                if (gameConfiguration.Monsters.FirstOrDefault(m => m.Number == entry.Monster && m.IsActive) is not { } monster
                    || eventMonsters.Contains(monster))
                {
                    continue;
                }

                var spawn = context.CreateNew<MonsterSpawnArea>();
                spawn.SetGuid(map.Number, spawnNumber++);
                spawn.GameMap = map;
                spawn.MonsterDefinition = monster;
                spawn.X1 = Clamp(Math.Min(entry.X1, entry.X2) - entry.Range);
                spawn.Y1 = Clamp(Math.Min(entry.Y1, entry.Y2) - entry.Range);
                spawn.X2 = Clamp(Math.Max(entry.X1, entry.X2) + entry.Range);
                spawn.Y2 = Clamp(Math.Max(entry.Y1, entry.Y2) + entry.Range);
                spawn.Quantity = entry.Quantity;
                spawn.Direction = entry.Direction is >= 0 and <= 7 ? (Direction)(entry.Direction + 1) : Direction.Undefined;
                // Harold stays where the file puts him (UpdateSeason2FixedMerchantsPlugIn); the other merchants wander.
                spawn.SpawnTrigger = wanderingMonsters.Contains(monster) && monster.Number != UpdateSeason2FixedMerchantsPlugIn.HaroldNumber
                    ? SpawnTrigger.Wandering
                    : SpawnTrigger.Automatic;
                map.MonsterSpawns.Add(spawn);
                count++;
            }
        }

        return count;
    }

    private static bool IsReplaced(MonsterSpawnArea spawn) => spawn.SpawnTrigger is SpawnTrigger.Automatic or SpawnTrigger.Wandering;

    private static byte Clamp(int value) => (byte)Math.Clamp(value, byte.MinValue, byte.MaxValue);

    private static Entry? ParseEntry(int sectionType, string[] tokens)
    {
        var numbers = new int[tokens.Length];
        for (var i = 0; i < tokens.Length; i++)
        {
            if (!int.TryParse(tokens[i], NumberStyles.Integer, CultureInfo.InvariantCulture, out numbers[i]))
            {
                return null;
            }
        }

        return sectionType switch
        {
            0 or 2 when numbers.Length >= 6
                => new Entry((short)numbers[0], (byte)numbers[1], (byte)numbers[2], (byte)numbers[3], (byte)numbers[4], (byte)numbers[3], (byte)numbers[4], numbers[5], 1),
            1 when numbers.Length >= 9
                => new Entry((short)numbers[0], (byte)numbers[1], (byte)numbers[2], (byte)numbers[3], (byte)numbers[4], (byte)numbers[5], (byte)numbers[6], numbers[7], (short)numbers[8]),
            _ => null,
        };
    }

    /// <summary>
    /// An entry of a MonsterSetBase file.
    /// </summary>
    /// <param name="Monster">The number of the monster or NPC.</param>
    /// <param name="Map">The number of the map.</param>
    /// <param name="Range">The range around the position(s) in which the monster spawns.</param>
    /// <param name="X1">The first x coordinate.</param>
    /// <param name="Y1">The first y coordinate.</param>
    /// <param name="X2">The second x coordinate.</param>
    /// <param name="Y2">The second y coordinate.</param>
    /// <param name="Direction">The direction, 0 to 7, or -1 for a random one.</param>
    /// <param name="Quantity">The number of monsters.</param>
    public sealed record Entry(short Monster, byte Map, byte Range, byte X1, byte Y1, byte X2, byte Y2, int Direction, short Quantity);
}
