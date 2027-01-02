// <copyright file="SpotChatCommand.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlugIns.ChatCommands;

using System.Runtime.InteropServices;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.GameLogic.NPC;
using MUnique.OpenMU.GameLogic.PlugIns.ChatCommands.Arguments;
using MUnique.OpenMU.Persistence;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// A chat command of game masters which creates a monster spot at their position, e.g. "/spot 43 5 junto".
/// The spot is saved to the database, unless it's a test ("/spot teste 43 5").
/// </summary>
[Guid("3D1F6B0A-94C7-4E52-A7D8-5B60E2C9F314")]
[PlugIn]
[Display(Name = nameof(PlugInResources.SpotChatCommand_Name), Description = nameof(PlugInResources.SpotChatCommand_Description), ResourceType = typeof(PlugInResources))]
[ChatCommandHelp(Command, typeof(SpotChatCommandArgs), CharacterStatus.GameMaster)]
public class SpotChatCommand : ChatCommandPlugInBase<SpotChatCommandArgs>
{
    private const string Command = "/spot";

    private const string TestWord = "teste";

    private const short MaximumQuantity = 30;

    private const byte NormalRadius = 4;

    /// <summary>
    /// The radius of a tight spot with up to 9 monsters, one per field.
    /// </summary>
    private const byte TightRadius = 1;

    private const byte BigTightRadius = 2;

    private const short TightRadiusCapacity = 9;

    /// <inheritdoc />
    public override string Key => Command;

    /// <inheritdoc />
    public override CharacterStatus MinCharacterStatusRequirement => CharacterStatus.GameMaster;

    /// <inheritdoc />
    public override ValueTask HandleCommandAsync(Player player, string command)
        => base.HandleCommandAsync(player, SortArguments(command));

    /// <inheritdoc />
    protected override async ValueTask DoHandleCommandAsync(Player player, SpotChatCommandArgs arguments)
    {
        var layout = arguments.Layout?.ToLowerInvariant() ?? SpotChatCommandArgs.NormalLayout;
        if (arguments.Quantity is < 1 or > MaximumQuantity
            || layout is not (SpotChatCommandArgs.NormalLayout or SpotChatCommandArgs.TightLayout))
        {
            await player.ShowLocalizedBlueMessageAsync(nameof(PlayerMessage.SpotUsage), MaximumQuantity).ConfigureAwait(false);
            return;
        }

        var monster = player.GameContext.Configuration.Monsters.FirstOrDefault(m => m.Number == arguments.MonsterNumber);
        if (monster is not { ObjectKind: NpcObjectKind.Monster, IsActive: true })
        {
            await player.ShowLocalizedBlueMessageAsync(nameof(PlayerMessage.MonsterNotFoundByNumber), arguments.MonsterNumber).ConfigureAwait(false);
            return;
        }

        if (player.CurrentMap is not { } map || player.CurrentMiniGame is not null)
        {
            await player.ShowLocalizedBlueMessageAsync(nameof(PlayerMessage.SpotNotPossibleHere)).ConfigureAwait(false);
            return;
        }

        var isTight = layout == SpotChatCommandArgs.TightLayout;
        var area = CreateSpawnArea(player, map, monster, arguments.Quantity, isTight);
        if (!CanSpawn(map, area))
        {
            await player.ShowLocalizedBlueMessageAsync(nameof(PlayerMessage.SpotNotPossibleHere)).ConfigureAwait(false);
            return;
        }

        if (arguments.IsTest)
        {
            await SpawnTestAsync(player, map, area).ConfigureAwait(false);
            await player.ShowLocalizedBlueMessageAsync(nameof(PlayerMessage.SpotTestCreated), area.Quantity, monster.Designation).ConfigureAwait(false);
            return;
        }

        if (player.GameContext.PersistenceContextProvider is not IMonsterSpawnStore store
            || !await store.AddSpawnAreaAsync(area).ConfigureAwait(false))
        {
            await player.ShowLocalizedBlueMessageAsync(nameof(PlayerMessage.SpotNotSaved)).ConfigureAwait(false);
            return;
        }

        player.Logger.LogInformation("{Name} created the spot {Area} on map {Map}.", player.Name, area, map.Definition.Name);
        await player.ShowLocalizedBlueMessageAsync(nameof(PlayerMessage.SpotCreated), area.Quantity, monster.Designation).ConfigureAwait(false);
    }

    /// <summary>
    /// Brings the words of the command into the order of the arguments, so that they may be anywhere, e.g. "/spot teste 43 5".
    /// </summary>
    private static string SortArguments(string command)
    {
        if (command.Contains('='))
        {
            return command;
        }

        var words = command.Split(' ', StringSplitOptions.RemoveEmptyEntries).Skip(1).ToList();
        if (words.RemoveAll(word => word.Equals(TestWord, StringComparison.OrdinalIgnoreCase)) > 0)
        {
            var layout = words.Find(word => !short.TryParse(word, out _)) ?? SpotChatCommandArgs.NormalLayout;
            return string.Join(' ', [Command, .. words.Where(word => short.TryParse(word, out _)), layout, bool.TrueString]);
        }

        return string.Join(' ', [Command, .. words.OrderBy(word => short.TryParse(word, out _) ? 0 : 1)]);
    }

    private static MonsterSpawnArea CreateSpawnArea(Player player, GameMap map, MonsterDefinition monster, short quantity, bool isTight)
    {
        var radius = !isTight ? NormalRadius : quantity <= TightRadiusCapacity ? TightRadius : BigTightRadius;
        var position = player.Position;
        return new MonsterSpawnArea
        {
            GameMap = map.Definition,
            MonsterDefinition = monster,
            SpawnTrigger = SpawnTrigger.Automatic,
            Quantity = quantity,
            X1 = (byte)Math.Max(position.X - radius, byte.MinValue),
            X2 = (byte)Math.Min(position.X + radius, byte.MaxValue),
            Y1 = (byte)Math.Max(position.Y - radius, byte.MinValue),
            Y2 = (byte)Math.Min(position.Y + radius, byte.MaxValue),

            // Without it, the monsters would wander away from each other.
            IsConfinedToArea = isTight,
        };
    }

    /// <summary>
    /// Determines whether at least half of the area is open ground, so that the monsters find a free field.
    /// </summary>
    private static bool CanSpawn(GameMap map, MonsterSpawnArea area)
    {
        var free = 0;
        for (int x = area.X1; x <= area.X2; x++)
        {
            for (int y = area.Y1; y <= area.Y2; y++)
            {
                if (map.Terrain.WalkMap[x, y] && !map.Terrain.SafezoneMap[x, y])
                {
                    free++;
                }
            }
        }

        return free * 2 >= (area.X2 - area.X1 + 1) * (area.Y2 - area.Y1 + 1);
    }

    private static async ValueTask SpawnTestAsync(Player player, GameMap map, MonsterSpawnArea area)
    {
        var context = player.GameContext;
        for (var i = 0; i < area.Quantity; i++)
        {
            var intelligence = new BasicMonsterIntelligence();
            var monster = new Monster(area, area.MonsterDefinition!, map, context.DropGenerator, intelligence, context.PlugInManager, context.PathFinderPool);
            intelligence.Npc = monster;
            monster.SpawnIndex = i;
            monster.Initialize();
            await map.AddAsync(monster).ConfigureAwait(false);
            monster.OnSpawn();
        }
    }
}
