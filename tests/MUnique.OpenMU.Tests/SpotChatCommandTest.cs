// <copyright file="SpotChatCommandTest.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Tests;

using System.Threading;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using MUnique.OpenMU.AttributeSystem;
using MUnique.OpenMU.DataModel.Attributes;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.DataModel.Configuration.Items;
using MUnique.OpenMU.DataModel.Entities;
using MUnique.OpenMU.GameLogic;
using MUnique.OpenMU.GameLogic.Attributes;
using MUnique.OpenMU.GameLogic.NPC;
using MUnique.OpenMU.GameLogic.PlugIns.ChatCommands;
using MUnique.OpenMU.Pathfinding;
using MUnique.OpenMU.Persistence;
using MUnique.OpenMU.Persistence.InMemory;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// Tests the <see cref="SpotChatCommand"/> and the <see cref="DeleteSpotChatCommand"/>.
/// </summary>
[TestFixture]
public class SpotChatCommandTest
{
    private const short MonsterNumber = 43;

    private const short MerchantNumber = 250;

    /// <summary>
    /// Tests the spot which each form of the command saves.
    /// </summary>
    /// <param name="command">The command.</param>
    /// <param name="quantity">The expected quantity.</param>
    /// <param name="size">The expected size of the area.</param>
    /// <param name="isTight">If set to <c>true</c>, the monsters have to stay in the area.</param>
    [TestCase("/spot 43 5", 5, 9, false)]
    [TestCase("/spot 43 5 normal", 5, 9, false)]
    [TestCase("/spot 43 5 junto", 5, 3, true)]
    [TestCase("/spot 43 5 JUNTO", 5, 3, true)]
    [TestCase("/spot junto 43 5", 5, 3, true)]
    [TestCase("/spot 43 12 junto", 12, 5, true)]
    [TestCase("/spot mob=43 qtd=5 tipo=junto", 5, 3, true)]
    public async ValueTask SavesTheSpotAsync(string command, int quantity, int size, bool isTight)
    {
        var (player, store) = await CreateGameMasterAsync().ConfigureAwait(false);

        await new SpotChatCommand().HandleCommandAsync(player, command).ConfigureAwait(false);

        var area = store.Added.Single();
        Assert.Multiple(() =>
        {
            Assert.That(area.MonsterDefinition!.Number, Is.EqualTo(MonsterNumber));
            Assert.That(area.GameMap, Is.SameAs(player.CurrentMap!.Definition));
            Assert.That(area.SpawnTrigger, Is.EqualTo(SpawnTrigger.Automatic));
            Assert.That(area.Quantity, Is.EqualTo(quantity));
            Assert.That(area.X2 - area.X1 + 1, Is.EqualTo(size));
            Assert.That(area.Y2 - area.Y1 + 1, Is.EqualTo(size));
            Assert.That((area.X1 + area.X2) / 2, Is.EqualTo(player.Position.X));
            Assert.That(area.IsConfinedToArea, Is.EqualTo(isTight));
        });
    }

    /// <summary>
    /// Tests that wrong commands save nothing.
    /// </summary>
    /// <param name="command">The command.</param>
    [TestCase("/spot")]
    [TestCase("/spot 43")]
    [TestCase("/spot 43 0")]
    [TestCase("/spot 43 31")]
    [TestCase("/spot 43 5 longe")]
    [TestCase("/spot 9999 5")]
    [TestCase("/spot 250 5")]
    public async ValueTask RefusesWrongCommandsAsync(string command)
    {
        var (player, store) = await CreateGameMasterAsync().ConfigureAwait(false);

        await new SpotChatCommand().HandleCommandAsync(player, command).ConfigureAwait(false);

        Assert.That(store.Added, Is.Empty);
        Assert.That(GetMonsters(player), Is.Empty);
    }

    /// <summary>
    /// Tests that there is no spot within a safe zone.
    /// </summary>
    [Test]
    public async ValueTask RefusesTheSafeZoneAsync()
    {
        var (player, store) = await CreateGameMasterAsync().ConfigureAwait(false);
        var terrain = player.CurrentMap!.Terrain;
        for (var x = 90; x < 110; x++)
        {
            for (var y = 90; y < 110; y++)
            {
                terrain.SafezoneMap[x, y] = true;
            }
        }

        await new SpotChatCommand().HandleCommandAsync(player, "/spot 43 5 junto").ConfigureAwait(false);

        Assert.That(store.Added, Is.Empty);
    }

    /// <summary>
    /// Tests that a test spot isn't saved, that its monsters stay together, and that it's the first one to be deleted.
    /// </summary>
    /// <param name="command">The command.</param>
    [TestCase("/spot teste 43 5 junto")]
    [TestCase("/spot 43 5 junto teste")]
    public async ValueTask TestSpotStaysTogetherAndIsRemovedAsync(string command)
    {
        var (player, store) = await CreateGameMasterAsync().ConfigureAwait(false);
        var saved = AddSavedSpot(player, 1);

        await new SpotChatCommand().HandleCommandAsync(player, command).ConfigureAwait(false);

        var monsters = GetMonsters(player);
        Assert.That(store.Added, Is.Empty);
        Assert.That(monsters, Has.Count.EqualTo(5));
        for (var i = 0; i < 50; i++)
        {
            foreach (var monster in monsters)
            {
                await monster.RandomMoveAsync().ConfigureAwait(false);
                Assert.That(Math.Abs(monster.Position.X - player.Position.X), Is.LessThanOrEqualTo(1));
                Assert.That(Math.Abs(monster.Position.Y - player.Position.Y), Is.LessThanOrEqualTo(1));
            }
        }

        await new DeleteSpotChatCommand().HandleCommandAsync(player, "/delspot").ConfigureAwait(false);
        Assert.That(GetMonsters(player), Is.Empty);
        Assert.That(monsters.Select(monster => monster.IsDisposed), Is.All.True);
        Assert.That(store.Removed, Is.Empty);

        await new DeleteSpotChatCommand().HandleCommandAsync(player, "/delspot").ConfigureAwait(false);
        Assert.That(store.Removed, Is.EqualTo(new[] { saved }));
    }

    /// <summary>
    /// Tests that the spot at the position is deleted, and neither a big area around it, nor an NPC or a spot elsewhere.
    /// </summary>
    [Test]
    public async ValueTask DeletesOnlyTheSpotHereAsync()
    {
        var (player, store) = await CreateGameMasterAsync().ConfigureAwait(false);
        AddSavedSpot(player, 30);
        AddSavedSpot(player, 1, 20);
        AddSavedSpot(player, 0).MonsterDefinition = player.GameContext.Configuration.Monsters.First(m => m.Number == MerchantNumber);

        await new DeleteSpotChatCommand().HandleCommandAsync(player, "/delspot").ConfigureAwait(false);
        Assert.That(store.Removed, Is.Empty);

        AddSavedSpot(player, 8);
        var smallest = AddSavedSpot(player, 2);
        await new DeleteSpotChatCommand().HandleCommandAsync(player, "/delspot").ConfigureAwait(false);
        Assert.That(store.Removed, Is.EqualTo(new[] { smallest }));
    }

    private static List<Monster> GetMonsters(Player player)
        => player.CurrentMap!.GetNpcsInRange(player.Position, 20).OfType<Monster>().ToList();

    private static MonsterSpawnArea AddSavedSpot(Player player, int radius, int offset = 0)
    {
        var x = player.Position.X + offset;
        var y = player.Position.Y;
        var area = new MonsterSpawnArea
        {
            GameMap = player.CurrentMap!.Definition,
            MonsterDefinition = player.GameContext.Configuration.Monsters.First(m => m.Number == MonsterNumber),
            SpawnTrigger = SpawnTrigger.Automatic,
            Quantity = 1,
            X1 = (byte)(x - radius),
            X2 = (byte)(x + radius),
            Y1 = (byte)(y - radius),
            Y2 = (byte)(y + radius),
        };
        player.CurrentMap.Definition.MonsterSpawns.Add(area);
        return area;
    }

    private static async ValueTask<(Player Player, SpawnStore Store)> CreateGameMasterAsync()
    {
        var configuration = PlayerTestHelper.CreateGameConfiguration();
        Mock.Get(configuration).Setup(c => c.Monsters).Returns(new List<MonsterDefinition>
        {
            CreateMonster(MonsterNumber, NpcObjectKind.Monster),
            CreateMonster(MerchantNumber, NpcObjectKind.PassiveNpc),
        });
        var store = new SpawnStore();
        var mapInitializer = new MapInitializer(configuration, new NullLogger<MapInitializer>(), NullDropGenerator.Instance, null);
        var gameContext = new GameContext(configuration, store, mapInitializer, new NullLoggerFactory(), new PlugInManager(null, new NullLoggerFactory(), null, null), NullDropGenerator.Instance, new ConfigurationChangeMediator());
        mapInitializer.PlugInManager = gameContext.PlugInManager;
        mapInitializer.PathFinderPool = gameContext.PathFinderPool;
        var player = await PlayerTestHelper.CreatePlayerAsync(gameContext).ConfigureAwait(false);
        player.SelectedCharacter!.CharacterStatus = CharacterStatus.GameMaster;
        player.Position = new Point(100, 100);
        return (player, store);
    }

    private static MonsterDefinition CreateMonster(short number, NpcObjectKind kind)
    {
        var monster = new Mock<MonsterDefinition>();
        monster.SetupAllProperties();
        monster.Setup(m => m.DropItemGroups).Returns(new List<DropItemGroup>());
        monster.Setup(m => m.Attributes).Returns(new List<MonsterAttribute>
        {
            new() { AttributeDefinition = Stats.Level, Value = 1 },
            new() { AttributeDefinition = Stats.MaximumHealth, Value = 100 },
        });
        monster.Object.Number = number;
        monster.Object.ObjectKind = kind;
        monster.Object.IsActive = true;
        monster.Object.MoveRange = 3;
        monster.Object.Designation = $"Monster {number}";
        return monster.Object;
    }

    private sealed class SpawnStore : InMemoryPersistenceContextProvider, IMonsterSpawnStore
    {
        public List<MonsterSpawnArea> Added { get; } = [];

        public List<MonsterSpawnArea> Removed { get; } = [];

        public ValueTask<bool> AddSpawnAreaAsync(MonsterSpawnArea spawnArea, CancellationToken cancellationToken = default)
        {
            this.Added.Add(spawnArea);
            return ValueTask.FromResult(true);
        }

        public ValueTask<bool> RemoveSpawnAreaAsync(MonsterSpawnArea spawnArea, CancellationToken cancellationToken = default)
        {
            this.Removed.Add(spawnArea);
            return ValueTask.FromResult(true);
        }
    }
}
