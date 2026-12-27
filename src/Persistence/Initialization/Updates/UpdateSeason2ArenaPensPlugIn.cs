// <copyright file="UpdateSeason2ArenaPensPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Updates;

using System.Runtime.InteropServices;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.PlugIns;
using ArenaMap = MUnique.OpenMU.Persistence.Initialization.Version075.Maps.Arena;

/// <summary>
/// Makes the fenced pens of the Arena enterable leveling spots of a Season 2 database: the players can walk into the
/// pens and out of them, the monsters of the pens stay inside.
/// </summary>
/// <remarks>
/// The MonsterSetBase file of Season 2 puts monster spots into the pens of the Arena. The fences of eleven pens were
/// closed in the terrain, so no player could enter them. Each of them has a gap in its fence between two pillars,
/// which the terrain blocked anyway; this update makes these tiles walkable, like the client of Season 2 with its
/// terrain file <c>Data/World7/EncTerrain7.att</c>. The fences stay blocked, and the pens aren't safezones.
/// The pen in the middle of the walkway already had an open entry, so its monsters walked out of it to the walkway.
/// The spawn areas of the pens are extended to the whole pen and confined to it
/// (<see cref="MonsterSpawnArea.IsConfinedToArea"/>), so the monsters neither wander nor chase out of their pen.
/// Other flags and tiles of the terrain and the other spawns stay as they are.
/// The file has spots of monsters of later seasons, too (Hero Mutant, Gigas Golem and Magic Skeleton), which aren't
/// imported, so their pens stay empty; a spot of them which exists when this update runs is confined, too.
/// </remarks>
[PlugIn]
[Display(Name = nameof(Properties.PlugInResources.UpdateSeason2ArenaPensPlugIn_Name), Description = nameof(Properties.PlugInResources.UpdateSeason2ArenaPensPlugIn_Description), ResourceType = typeof(Properties.PlugInResources))]
[Guid("90845364-A8EC-4B5A-B6D0-E026A06F1042")]
public class UpdateSeason2ArenaPensPlugIn : UpdatePlugInBase
{
    /// <summary>
    /// The size of the header of the terrain data, before the attributes of the tiles.
    /// </summary>
    private const int TerrainHeaderSize = 3;

    /// <summary>
    /// The number of tiles in one row of the terrain.
    /// </summary>
    private const int TerrainSize = 256;

    /// <inheritdoc />
    public override string Name => Properties.PlugInResources.UpdateSeason2ArenaPensPlugIn_Name;

    /// <inheritdoc />
    public override string Description => Properties.PlugInResources.UpdateSeason2ArenaPensPlugIn_Description;

    /// <inheritdoc />
    public override string DataInitializationKey => VersionSeason2.DataInitialization.Id;

    /// <inheritdoc />
    public override bool IsMandatory => true;

    /// <inheritdoc />
    public override DateTime CreatedAt => new(2026, 12, 26, 23, 0, 0, DateTimeKind.Utc);

    /// <summary>
    /// Gets the tiles of the gaps in the fences of the pens, which the players walk through.
    /// They are the tiles between the two pillars of a gap, e.g. 53/81 and 53/82 for the pen of the Hero Mutants.
    /// </summary>
    internal static IReadOnlyList<(byte X, byte Y)> EntryTiles { get; } =
    [
        (16, 38), (16, 39), (35, 38), (35, 39), (53, 38), (53, 39),
        (16, 56), (16, 57), (35, 56), (35, 57), (53, 56), (53, 57),
        (16, 74), (16, 75), (35, 74), (35, 75), (53, 81), (53, 82),
        (16, 86), (17, 86), (16, 87), (29, 86), (30, 86),
    ];

    /// <summary>
    /// Gets the spots of the pens: the monster, the center of its spot in the MonsterSetBase file and the inside of
    /// its pen. The pen of the Hero Mutants and Gigas Golems, and the one in the middle are shared by two spots.
    /// </summary>
    internal static IReadOnlyList<PenSpot> Spots { get; } =
    [
        new(360, 12, 39, 6, 34, 15, 43), // Dread Fear
        new(433, 30, 39, 25, 34, 34, 43), // Magic Skeleton
        new(75, 48, 38, 42, 34, 52, 44), // Great Drakan
        new(357, 12, 56, 6, 52, 15, 61), // Genocider
        new(355, 30, 57, 25, 52, 34, 61), // Kentauros
        new(290, 48, 57, 42, 52, 52, 62), // Lizard Warrior
        new(74, 12, 75, 6, 70, 15, 79), // Alpha Crust
        new(306, 30, 75, 25, 70, 35, 79), // Death Rider
        new(303, 47, 71, 42, 69, 52, 80), // Gigas Golem
        new(300, 47, 88, 42, 81, 52, 98), // Hero Mutant
        new(72, 12, 91, 6, 87, 15, 98), // Phantom Knight
        new(67, 30, 92, 25, 87, 34, 98), // Metal Balrog
        new(268, 69, 72, 61, 62, 71, 74), // Death Angel, in the middle
        new(273, 69, 76, 61, 75, 71, 88), // Necron, in the middle
    ];

    /// <summary>
    /// Opens the entries of the pens of the Arena and confines the spots of the pens to them.
    /// </summary>
    /// <param name="gameConfiguration">The game configuration.</param>
    internal static void OpenPensAndConfineSpots(GameConfiguration gameConfiguration)
    {
        foreach (var map in gameConfiguration.Maps.Where(map => map is { Number: ArenaMap.Number, Discriminator: 0 }))
        {
            OpenEntries(map);
            ConfineSpots(map);
        }
    }

    /// <inheritdoc />
    protected override ValueTask ApplyAsync(IContext context, GameConfiguration gameConfiguration)
    {
        OpenPensAndConfineSpots(gameConfiguration);
        return ValueTask.CompletedTask;
    }

    private static void OpenEntries(GameMapDefinition map)
    {
        const int minimumLength = TerrainHeaderSize + (TerrainSize * TerrainSize);
        const byte blocked = (byte)TerrainAttributeType.Blocked;
        if (map.TerrainData is not { Length: >= minimumLength } terrainData
            || EntryTiles.All(tile => (terrainData[GetOffset(tile)] & blocked) == 0))
        {
            return;
        }

        // A new array, so that the persistence layer recognizes the change.
        var changedTerrainData = terrainData.ToArray();
        foreach (var tile in EntryTiles)
        {
            changedTerrainData[GetOffset(tile)] &= unchecked((byte)~blocked);
        }

        map.TerrainData = changedTerrainData;
    }

    private static void ConfineSpots(GameMapDefinition map)
    {
        foreach (var spot in Spots)
        {
            foreach (var spawn in map.MonsterSpawns.Where(spot.Matches))
            {
                spawn.X1 = spot.X1;
                spawn.Y1 = spot.Y1;
                spawn.X2 = spot.X2;
                spawn.Y2 = spot.Y2;
                spawn.IsConfinedToArea = true;
            }
        }
    }

    private static int GetOffset((byte X, byte Y) tile) => TerrainHeaderSize + (tile.Y * TerrainSize) + tile.X;

    /// <summary>
    /// A monster spot in a pen of the Arena.
    /// </summary>
    /// <param name="MonsterNumber">The number of the monster.</param>
    /// <param name="CenterX">The x coordinate of the center of the spot in the MonsterSetBase file.</param>
    /// <param name="CenterY">The y coordinate of the center of the spot in the MonsterSetBase file.</param>
    /// <param name="X1">The smallest x coordinate inside the pen.</param>
    /// <param name="Y1">The smallest y coordinate inside the pen.</param>
    /// <param name="X2">The largest x coordinate inside the pen.</param>
    /// <param name="Y2">The largest y coordinate inside the pen.</param>
    internal sealed record PenSpot(short MonsterNumber, byte CenterX, byte CenterY, byte X1, byte Y1, byte X2, byte Y2)
    {
        /// <summary>
        /// Determines whether the spawn area is the one of this spot: the monster is the same and the area contains
        /// the center, before and after the update.
        /// </summary>
        /// <param name="spawn">The spawn area.</param>
        /// <returns><c>true</c>, if the spawn area is the one of this spot.</returns>
        public bool Matches(MonsterSpawnArea spawn)
            => spawn.MonsterDefinition?.Number == this.MonsterNumber
               && spawn.SpawnTrigger == SpawnTrigger.Automatic
               && spawn.X1 <= this.CenterX && this.CenterX <= spawn.X2
               && spawn.Y1 <= this.CenterY && this.CenterY <= spawn.Y2;
    }
}
