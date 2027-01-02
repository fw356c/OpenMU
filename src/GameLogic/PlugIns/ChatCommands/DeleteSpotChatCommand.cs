// <copyright file="DeleteSpotChatCommand.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlugIns.ChatCommands;

using System.Runtime.InteropServices;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.GameLogic.NPC;
using MUnique.OpenMU.GameLogic.PlugIns.ChatCommands.Arguments;
using MUnique.OpenMU.Pathfinding;
using MUnique.OpenMU.Persistence;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// A chat command of game masters which deletes the monster spot at their position. Test spots go first.
/// </summary>
[Guid("A8527C1E-6D3B-4F09-8E41-C27F905BD6A3")]
[PlugIn]
[Display(Name = nameof(PlugInResources.DeleteSpotChatCommand_Name), Description = nameof(PlugInResources.DeleteSpotChatCommand_Description), ResourceType = typeof(PlugInResources))]
[ChatCommandHelp(Command, CharacterStatus.GameMaster)]
public class DeleteSpotChatCommand : ChatCommandPlugInBase<EmptyChatCommandArgs>
{
    private const string Command = "/delspot";

    /// <summary>
    /// The game master may stand a bit beside a spot.
    /// </summary>
    private const int Tolerance = 2;

    /// <summary>
    /// Bigger areas fill a part of the map instead of being a spot, so they're only deleted in the admin panel.
    /// </summary>
    private const int MaximumSize = 20;

    /// <inheritdoc />
    public override string Key => Command;

    /// <inheritdoc />
    public override CharacterStatus MinCharacterStatusRequirement => CharacterStatus.GameMaster;

    /// <inheritdoc />
    protected override async ValueTask DoHandleCommandAsync(Player player, EmptyChatCommandArgs arguments)
    {
        if (player.CurrentMap is not { } map || player.CurrentMiniGame is not null)
        {
            await player.ShowLocalizedBlueMessageAsync(nameof(PlayerMessage.SpotNotFound)).ConfigureAwait(false);
            return;
        }

        var monsters = map.GetNpcsInRange(player.Position, byte.MaxValue).OfType<Monster>().ToList();
        var testAreas = monsters
            .Where(monster => !monster.IsSummonedMonster)
            .Select(monster => monster.SpawnArea)
            .Distinct(ReferenceEqualityComparer.Instance)
            .OfType<MonsterSpawnArea>()
            .Where(area => !map.Definition.MonsterSpawns.Contains(area));
        if (FindSpot(testAreas, player.Position) is { } testArea)
        {
            foreach (var monster in monsters.Where(monster => ReferenceEquals(monster.SpawnArea, testArea)))
            {
                await monster.DisposeAsync().ConfigureAwait(false);
            }

            await player.ShowLocalizedBlueMessageAsync(nameof(PlayerMessage.SpotTestRemoved), testArea.Quantity, testArea.MonsterDefinition!.Designation).ConfigureAwait(false);
            return;
        }

        if (FindSpot(map.Definition.MonsterSpawns, player.Position) is not { } spot)
        {
            await player.ShowLocalizedBlueMessageAsync(nameof(PlayerMessage.SpotNotFound)).ConfigureAwait(false);
            return;
        }

        if (player.GameContext.PersistenceContextProvider is not IMonsterSpawnStore store
            || !await store.RemoveSpawnAreaAsync(spot).ConfigureAwait(false))
        {
            await player.ShowLocalizedBlueMessageAsync(nameof(PlayerMessage.SpotNotSaved)).ConfigureAwait(false);
            return;
        }

        player.Logger.LogInformation("{Name} deleted the spot {Area} on map {Map}.", player.Name, spot, map.Definition.Name);
        await player.ShowLocalizedBlueMessageAsync(nameof(PlayerMessage.SpotRemoved), spot.Quantity, spot.MonsterDefinition!.Designation, spot.MonsterDefinition.Number).ConfigureAwait(false);
    }

    /// <summary>
    /// Finds the spot at the position: the nearest one, and the smallest of several which contain it.
    /// </summary>
    private static MonsterSpawnArea? FindSpot(IEnumerable<MonsterSpawnArea> areas, Point position)
        => areas
            .Where(area => area is { SpawnTrigger: SpawnTrigger.Automatic, MonsterDefinition.ObjectKind: NpcObjectKind.Monster }
                && area.X2 - area.X1 < MaximumSize
                && area.Y2 - area.Y1 < MaximumSize)
            .Select(area => (Area: area, Distance: GetDistance(area, position)))
            .Where(entry => entry.Distance <= Tolerance)
            .OrderBy(entry => entry.Distance)
            .ThenBy(entry => (entry.Area.X2 - entry.Area.X1 + 1) * (entry.Area.Y2 - entry.Area.Y1 + 1))
            .Select(entry => entry.Area)
            .FirstOrDefault();

    private static int GetDistance(MonsterSpawnArea area, Point position)
        => Math.Max(
            Math.Max(area.X1 - position.X, position.X - area.X2),
            Math.Max(Math.Max(area.Y1 - position.Y, position.Y - area.Y2), 0));
}
