// <copyright file="BossFightTest.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Tests;

using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using MUnique.OpenMU.DataModel;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.DataModel.Entities;
using MUnique.OpenMU.GameLogic;
using MUnique.OpenMU.GameLogic.Attributes;
using MUnique.OpenMU.GameLogic.Bosses;
using MUnique.OpenMU.GameLogic.NPC;
using MUnique.OpenMU.Pathfinding;
using MonsterAttribute = MUnique.OpenMU.Persistence.BasicModel.MonsterAttribute;
using MonsterDefinition = MUnique.OpenMU.Persistence.BasicModel.MonsterDefinition;

/// <summary>
/// Tests for the rules of the <see cref="BossFightFeaturePlugIn"/>.
/// </summary>
[TestFixture]
public class BossFightTest
{
    private const short BossNumber = 275;

    private const short NormalNumber = 1;

    /// <summary>
    /// The drop of a boss goes to the player who dealt the most damage, that of another monster to the killer.
    /// </summary>
    /// <param name="monsterNumber">The number of the monster.</param>
    /// <param name="killerGetsDrop">If set to <c>true</c>, the killer gets the drop.</param>
    [TestCase(BossNumber, false)]
    [TestCase(NormalNumber, true)]
    public async Task DropGoesToHighestDamageAsync(short monsterNumber, bool killerGetsDrop)
    {
        var (gameContext, drops) = CreateGameContext();
        var fighter = await CreatePlayerAsync(gameContext).ConfigureAwait(false);
        var killer = await CreatePlayerAsync(gameContext).ConfigureAwait(false);
        var monster = await CreateMonsterAsync(gameContext, monsterNumber, drops.Generator).ConfigureAwait(false);

        await monster.ApplyDamageAsync(fighter, 900).ConfigureAwait(false);
        await monster.ApplyDamageAsync(killer, 50_000).ConfigureAwait(false);

        Assert.That(drops.Owners, Is.EqualTo(new[] { killerGetsDrop ? killer : fighter }));
    }

    /// <summary>
    /// The damage of the members of a party counts together, so the party gets the drop before a stronger lone player.
    /// </summary>
    [Test]
    public async Task DamageOfPartyCountsTogetherAsync()
    {
        var (gameContext, drops) = CreateGameContext();
        var first = await CreatePlayerAsync(gameContext).ConfigureAwait(false);
        var second = await CreatePlayerAsync(gameContext).ConfigureAwait(false);
        var loner = await CreatePlayerAsync(gameContext).ConfigureAwait(false);
        var party = new Party(new PartyManager(5, new NullLogger<Party>()), 5, new NullLogger<Party>());
        await party.AddAsync(first).ConfigureAwait(false);
        await party.AddAsync(second).ConfigureAwait(false);
        var monster = await CreateMonsterAsync(gameContext, BossNumber, drops.Generator).ConfigureAwait(false);

        await monster.ApplyDamageAsync(first, 250).ConfigureAwait(false);
        await monster.ApplyDamageAsync(second, 350).ConfigureAwait(false);
        await monster.ApplyDamageAsync(loner, 400).ConfigureAwait(false);

        Assert.That(drops.Owners, Is.EqualTo(new[] { second }));
    }

    /// <summary>
    /// Who left the map can't get the drop; then, it goes to the next one.
    /// </summary>
    [Test]
    public async Task PlayerWhoLeftGetsNoDropAsync()
    {
        var (gameContext, drops) = CreateGameContext();
        var left = await CreatePlayerAsync(gameContext).ConfigureAwait(false);
        var killer = await CreatePlayerAsync(gameContext).ConfigureAwait(false);
        var monster = await CreateMonsterAsync(gameContext, BossNumber, drops.Generator).ConfigureAwait(false);

        await monster.ApplyDamageAsync(left, 900).ConfigureAwait(false);
        await left.CurrentMap!.RemoveAsync(left).ConfigureAwait(false);
        left.GetType().GetProperty(nameof(Player.CurrentMap))!.SetValue(left, null);
        await monster.ApplyDamageAsync(killer, 100).ConfigureAwait(false);

        Assert.That(drops.Owners, Is.EqualTo(new[] { killer }));
    }

    /// <summary>
    /// The damage of a former life of the boss doesn't count anymore after it respawned.
    /// </summary>
    [Test]
    public async Task DamageIsForgottenAtRespawnAsync()
    {
        var (gameContext, drops) = CreateGameContext();
        var early = await CreatePlayerAsync(gameContext).ConfigureAwait(false);
        var killer = await CreatePlayerAsync(gameContext).ConfigureAwait(false);
        var monster = await CreateMonsterAsync(gameContext, BossNumber, drops.Generator).ConfigureAwait(false);

        await monster.ApplyDamageAsync(early, 900).ConfigureAwait(false);
        monster.Initialize();
        await monster.ApplyDamageAsync(early, 100).ConfigureAwait(false);
        await monster.ApplyDamageAsync(killer, 900).ConfigureAwait(false);

        Assert.That(drops.Owners, Is.EqualTo(new[] { killer }));
    }

    /// <summary>
    /// When its interval elapsed, the attack of a boss hits all players in range, once; before and after, just its target.
    /// </summary>
    [Test]
    public async Task AreaAttackHitsPlayersInRangeAsync()
    {
        var (gameContext, drops) = CreateGameContext(TimeSpan.FromMilliseconds(300));
        var target = await CreatePlayerAsync(gameContext, 101).ConfigureAwait(false);
        var near = await CreatePlayerAsync(gameContext, 105).ConfigureAwait(false);
        var far = await CreatePlayerAsync(gameContext, 115).ConfigureAwait(false);
        var monster = await CreateMonsterAsync(gameContext, BossNumber, drops.Generator).ConfigureAwait(false);

        await monster.AttackAsync(target).ConfigureAwait(false);
        Assert.That(GetLostHealth(target), Is.GreaterThan(0));
        Assert.That(GetLostHealth(near), Is.Zero, "The first attack is a normal one.");

        await Task.Delay(400).ConfigureAwait(false);
        await monster.AttackAsync(target).ConfigureAwait(false);
        var lostByArea = GetLostHealth(near);
        Assert.That(lostByArea, Is.GreaterThan(0));
        Assert.That(GetLostHealth(far), Is.Zero);

        await monster.AttackAsync(target).ConfigureAwait(false);
        Assert.That(GetLostHealth(near), Is.EqualTo(lostByArea), "The next attack is a normal one again.");
    }

    /// <summary>
    /// The hit of a boss wears out a pet only up to the limit, while the same hit of another monster destroys it.
    /// </summary>
    /// <param name="monsterNumber">The number of the monster.</param>
    /// <param name="petSurvives">If set to <c>true</c>, the pet survives the hit.</param>
    [TestCase(BossNumber, true)]
    [TestCase(NormalNumber, false)]
    public async Task PetSurvivesHitOfBossAsync(short monsterNumber, bool petSurvives)
    {
        var (gameContext, drops) = CreateGameContext();
        gameContext.Configuration.DamagePerOneItemDurability = 69;
        gameContext.Configuration.DamagePerOnePetDurability = 100;
        var player = await CreatePlayerAsync(gameContext).ConfigureAwait(false);
        var imp = new Persistence.BasicModel.Item { Definition = new Persistence.BasicModel.ItemDefinition { Group = 13, Number = 1, Durability = 255, Width = 1, Height = 1 }, Durability = 255 };
        await player.Inventory!.AddItemAsync(InventoryConstants.PetSlot, imp).ConfigureAwait(false);
        var monster = await CreateMonsterAsync(gameContext, monsterNumber, drops.Generator, 80_000).ConfigureAwait(false);
        player.Attributes![Stats.CurrentHealth] = 1_000_000;

        await monster.AttackAsync(player).ConfigureAwait(false);

        Assert.That(imp.Durability, petSurvives ? Is.InRange(254, 254.9) : Is.Zero);
    }

    private static float GetLostHealth(Player player) => 100_000 - player.Attributes![Stats.CurrentHealth] - player.Attributes[Stats.CurrentShield];

    private static (IGameContext GameContext, DropRecorder Drops) CreateGameContext(TimeSpan areaAttackInterval = default)
    {
        var gameContext = GameContextTestHelper.CreateGameContext();
        var configuration = new BossFightConfiguration
        {
            Monsters = [new BossFightMonster { MonsterNumber = BossNumber, AreaAttackInterval = areaAttackInterval, AreaAttackRange = 8 }],
        };
        gameContext.FeaturePlugIns.GetPlugIn<BossFightFeaturePlugIn>()!.Configuration = configuration;
        return (gameContext, new DropRecorder());
    }

    private static async ValueTask<Player> CreatePlayerAsync(IGameContext gameContext, byte x = 101)
    {
        var player = await PlayerTestHelper.CreatePlayerAsync(gameContext).ConfigureAwait(false);
        player.SelectedCharacter!.Id = Guid.NewGuid();

        // It's added again at its position, so that the map finds it there.
        var map = player.CurrentMap!;
        await map.RemoveAsync(player).ConfigureAwait(false);
        player.Position = new Point(x, 100);
        await map.AddAsync(player).ConfigureAwait(false);
        player.Attributes![Stats.CurrentShield] = 0;
        player.Attributes[Stats.CurrentHealth] = 100_000;
        return player;
    }

    private static async ValueTask<Monster> CreateMonsterAsync(IGameContext gameContext, short number, IDropGenerator dropGenerator, int damage = 1000)
    {
        // A unique id, because the attributes of monster definitions are cached by their id.
        var definition = new MonsterDefinition { Id = Guid.NewGuid(), Number = number, ObjectKind = NpcObjectKind.Monster };
        definition.Attributes.Add(new MonsterAttribute { AttributeDefinition = Stats.Level, Value = 100 });
        definition.Attributes.Add(new MonsterAttribute { AttributeDefinition = Stats.MaximumHealth, Value = 1000 });
        definition.Attributes.Add(new MonsterAttribute { AttributeDefinition = Stats.MinimumPhysBaseDmg, Value = damage });
        definition.Attributes.Add(new MonsterAttribute { AttributeDefinition = Stats.MaximumPhysBaseDmg, Value = damage + 1 });
        definition.Attributes.Add(new MonsterAttribute { AttributeDefinition = Stats.AttackRatePvm, Value = 100_000 });
        var map = await gameContext.GetMapAsync(0).ConfigureAwait(false);
        var spawnArea = new MonsterSpawnArea { MonsterDefinition = definition, GameMap = map!.Definition, X1 = 100, Y1 = 100, X2 = 100, Y2 = 100, Quantity = 1 };
        var monster = new Monster(spawnArea, definition, map, dropGenerator, new Mock<INpcIntelligence>().Object, gameContext.PlugInManager, gameContext.PathFinderPool)
        {
            DropDelay = TimeSpan.Zero,
        };
        monster.Initialize();
        await map.AddAsync(monster).ConfigureAwait(false);
        return monster;
    }

    private sealed class DropRecorder
    {
        public DropRecorder()
        {
            var generator = new Mock<IDropGenerator>();
            generator.Setup(g => g.GenerateItemDropsAsync(It.IsAny<DataModel.Configuration.MonsterDefinition>(), It.IsAny<int>(), It.IsAny<Player>()))
                .Callback<DataModel.Configuration.MonsterDefinition, int, Player>((_, _, owner) => this.Owners.Add(owner))
                .Returns(ValueTask.FromResult<(IEnumerable<Item> Items, uint? Money)>(([], null)));
            this.Generator = generator.Object;
        }

        public List<Player> Owners { get; } = [];

        public IDropGenerator Generator { get; }
    }
}
