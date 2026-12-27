// <copyright file="UpdateSeason2NoEventMonstersInArenaPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Updates;

using System.Runtime.InteropServices;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.PlugIns;
using ArenaMap = MUnique.OpenMU.Persistence.Initialization.Version075.Maps.Arena;

/// <summary>
/// Removes the spawns of event and structure monsters from the Arena of a Season 2 database, so that it only has
/// leveling monsters (and its NPCs).
/// </summary>
/// <remarks>
/// The MonsterSetBase file of Season 2 put three Guardian Statues (283) of the castle siege into the middle of the
/// Arena, at 61/50, 61/39 and 69/45, which the client draws as orange ghosts outside of the siege, and a spot of the
/// Chaos Castle monster 173 at 67/56, whose move range of 50 is made for the small, closed Chaos Castle, so it roams
/// the whole Arena. The leveling monsters of other maps stay, as well as the NPCs.
/// </remarks>
[PlugIn]
[Display(Name = nameof(Properties.PlugInResources.UpdateSeason2NoEventMonstersInArenaPlugIn_Name), Description = nameof(Properties.PlugInResources.UpdateSeason2NoEventMonstersInArenaPlugIn_Description), ResourceType = typeof(Properties.PlugInResources))]
[Guid("3C1F6E52-9B7A-4D0E-8A15-6F2B9C47D813")]
public class UpdateSeason2NoEventMonstersInArenaPlugIn : UpdatePlugInBase
{
    /// <inheritdoc />
    public override string Name => Properties.PlugInResources.UpdateSeason2NoEventMonstersInArenaPlugIn_Name;

    /// <inheritdoc />
    public override string Description => Properties.PlugInResources.UpdateSeason2NoEventMonstersInArenaPlugIn_Description;

    /// <inheritdoc />
    public override string DataInitializationKey => VersionSeason2.DataInitialization.Id;

    /// <inheritdoc />
    public override bool IsMandatory => true;

    /// <inheritdoc />
    public override DateTime CreatedAt => new(2026, 12, 27, 12, 0, 0, DateTimeKind.Utc);

    /// <summary>
    /// Determines whether the monster belongs to an event or is a structure, instead of being a leveling monster or
    /// an NPC: the gates, statues, traps and destructible objects, e.g. of the castle siege, Crywolf, Kanturu and Blood
    /// Castle, and the monsters of Chaos Castle.
    /// </summary>
    /// <param name="monster">The monster.</param>
    /// <returns><c>true</c>, if the monster belongs to an event or is a structure.</returns>
    internal static bool IsEventMonster(MonsterDefinition monster)
        => monster.ObjectKind is NpcObjectKind.Gate or NpcObjectKind.Statue or NpcObjectKind.Trap or NpcObjectKind.Destructible
           || monster.Number is (>= 162 and <= 173) or 426 or 427;

    /// <summary>
    /// Removes the automatic and wandering spawns of event and structure monsters from the Arena.
    /// </summary>
    /// <param name="context">The context.</param>
    /// <param name="gameConfiguration">The game configuration.</param>
    /// <returns>The task.</returns>
    internal static async ValueTask RemoveEventMonstersFromArenaAsync(IContext context, GameConfiguration gameConfiguration)
    {
        foreach (var map in gameConfiguration.Maps.Where(map => map is { Number: ArenaMap.Number, Discriminator: 0 }))
        {
            var eventSpawns = map.MonsterSpawns
                .Where(spawn => spawn.SpawnTrigger is SpawnTrigger.Automatic or SpawnTrigger.Wandering
                                && spawn.MonsterDefinition is { } monster && IsEventMonster(monster))
                .ToList();
            foreach (var spawn in eventSpawns)
            {
                map.MonsterSpawns.Remove(spawn);
                await context.DeleteAsync(spawn).ConfigureAwait(false);
            }
        }
    }

    /// <inheritdoc />
    protected override ValueTask ApplyAsync(IContext context, GameConfiguration gameConfiguration)
        => RemoveEventMonstersFromArenaAsync(context, gameConfiguration);
}
