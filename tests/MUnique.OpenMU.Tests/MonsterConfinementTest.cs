// <copyright file="MonsterConfinementTest.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Tests;

using Moq;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.GameLogic;
using MUnique.OpenMU.GameLogic.Attributes;
using MUnique.OpenMU.GameLogic.NPC;
using MUnique.OpenMU.Pathfinding;
using MonsterAttribute = MUnique.OpenMU.Persistence.BasicModel.MonsterAttribute;
using MonsterDefinition = MUnique.OpenMU.Persistence.BasicModel.MonsterDefinition;

/// <summary>
/// Tests for the monsters of a spawn area which is confined (<see cref="MonsterSpawnArea.IsConfinedToArea"/>).
/// </summary>
[TestFixture]
public class MonsterConfinementTest
{
    /// <summary>
    /// The x coordinate of a wall which divides the area, see <see cref="BuildWallAsync"/>.
    /// </summary>
    private const byte WallX = 105;

    /// <summary>
    /// The spawn area, like a pen.
    /// </summary>
    private static readonly GridArea Area = new(100, 100, 110, 110);

    /// <summary>
    /// Tests that the random walks of a confined monster never end outside of its area,
    /// also when it starts at the border.
    /// </summary>
    [Test]
    public async Task RandomWalkStaysInAreaAsync()
    {
        var gameContext = GameContextTestHelper.CreateGameContext();
        var monster = await CreateMonsterAsync(gameContext, isConfined: true, moveRange: 5).ConfigureAwait(false);
        foreach (var start in new Point[] { new(100, 100), new(110, 110), new(105, 100), new(110, 104) })
        {
            for (var i = 0; i < 100; i++)
            {
                await monster.MoveAsync(start).ConfigureAwait(false);
                await monster.RandomMoveAsync().ConfigureAwait(false);
                var target = monster.WalkTarget;
                await monster.StopWalkingAsync().ConfigureAwait(false);
                Assert.That(target == default || Area.Contains(target), Is.True, $"walked from {start} to {target}");
            }
        }
    }

    /// <summary>
    /// Tests that a confined monster doesn't take the shortest path, when it leads out of its area, but the way inside.
    /// </summary>
    [Test]
    public async Task PathStaysInAreaAsync()
    {
        var gameContext = GameContextTestHelper.CreateGameContext();
        var confined = await CreateMonsterAsync(gameContext, isConfined: true).ConfigureAwait(false);
        var unconfined = await CreateMonsterAsync(gameContext, isConfined: false).ConfigureAwait(false);
        await BuildWallAsync(confined.CurrentMap).ConfigureAwait(false);
        var start = new Point(101, 104);
        var end = new Point(109, 104);

        var confinedSteps = await WalkAsync(confined, start, end).ConfigureAwait(false);
        var unconfinedSteps = await WalkAsync(unconfined, start, end).ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(unconfinedSteps.Any(step => !Area.Contains(step.To)), Is.True, "The shortest path leaves the area.");
            Assert.That(confinedSteps, Is.Not.Empty);
            Assert.That(confinedSteps.Select(step => step.To), Is.All.Matches<Point>(Area.Contains));
            Assert.That(confined.WalkTarget, Is.EqualTo(end));
        });
    }

    /// <summary>
    /// Tests that a confined monster which walks towards a target outside of its area stops at the border,
    /// and that a confined monster which is outside, e.g. after a push, walks back.
    /// </summary>
    [Test]
    public async Task WalkToOutsideEndsAtBorderAsync()
    {
        var gameContext = GameContextTestHelper.CreateGameContext();
        var monster = await CreateMonsterAsync(gameContext, isConfined: true).ConfigureAwait(false);

        var steps = await WalkAsync(monster, new Point(106, 104), new Point(118, 104)).ConfigureAwait(false);
        Assert.That(steps.Select(step => step.To), Is.All.Matches<Point>(Area.Contains));
        Assert.That(monster.WalkTarget, Is.EqualTo(new Point(110, 104)));

        await monster.StopWalkingAsync().ConfigureAwait(false);
        await monster.MoveAsync(new Point(110, 104)).ConfigureAwait(false);
        Assert.That(await monster.WalkToAsync(new Point(118, 104)).ConfigureAwait(false), Is.False, "It's already at the border.");
        Assert.That(monster.IsConfinedAwayFrom(new Point(118, 104)), Is.True);
        Assert.That(monster.IsConfinedAwayFrom(new Point(108, 104)), Is.False);

        await WalkAsync(monster, new Point(114, 104), new Point(118, 104)).ConfigureAwait(false);
        Assert.That(monster.WalkTarget, Is.EqualTo(new Point(110, 104)), "It walks back into its area.");
    }

    /// <summary>
    /// Tests that a player walks in and out of the area of confined monsters.
    /// </summary>
    [Test]
    public async Task PlayerWalksOutOfAreaAsync()
    {
        var gameContext = GameContextTestHelper.CreateGameContext();
        await CreateMonsterAsync(gameContext, isConfined: true).ConfigureAwait(false);
        var player = await PlayerTestHelper.CreatePlayerAsync(gameContext).ConfigureAwait(false);
        await player.MoveAsync(new Point(109, 104)).ConfigureAwait(false);

        var target = new Point(112, 104);
        var steps = new WalkingStep[]
        {
            new(new Point(109, 104), new Point(110, 104), new Point(109, 104).GetDirectionTo(new Point(110, 104))),
            new(new Point(110, 104), new Point(111, 104), new Point(110, 104).GetDirectionTo(new Point(111, 104))),
            new(new Point(111, 104), target, new Point(111, 104).GetDirectionTo(target)),
        };
        await player.WalkToAsync(target, steps).ConfigureAwait(false);

        Assert.That(player.WalkTarget, Is.EqualTo(target));
    }

    private static async ValueTask<WalkingStep[]> WalkAsync(Monster monster, Point start, Point end)
    {
        await monster.StopWalkingAsync().ConfigureAwait(false);
        await monster.MoveAsync(start).ConfigureAwait(false);
        await monster.WalkToAsync(end).ConfigureAwait(false);
        var steps = new WalkingStep[16];
        var count = await monster.GetStepsAsync(steps).ConfigureAwait(false);
        return steps[..count];
    }

    /// <summary>
    /// Builds a wall at <see cref="WallX"/> from 105/95 to 105/109, with a gap at 105/99, outside of the area.
    /// The shortest way from the west to the east of the wall leads through the gap, the way inside of the area
    /// around the end of the wall at 105/110.
    /// </summary>
    private static ValueTask BuildWallAsync(GameMap map)
    {
        for (byte y = 95; y <= 109; y++)
        {
            if (y != 99)
            {
                map.Terrain.ApplyTerrainAttribute(WallX, y, TerrainAttributeType.Blocked, true);
            }
        }

        return ValueTask.CompletedTask;
    }

    private static async ValueTask<Monster> CreateMonsterAsync(IGameContext gameContext, bool isConfined, byte moveRange = 3)
    {
        // A unique id, because the attributes of monster definitions are cached by their id.
        var monsterDefinition = new MonsterDefinition
        {
            Id = Guid.NewGuid(),
            ObjectKind = NpcObjectKind.Monster,
            MoveRange = moveRange,

            // Slow, so that the walks don't end before the tests look at them.
            MoveDelay = TimeSpan.FromSeconds(10),
        };
        monsterDefinition.Attributes.Add(new MonsterAttribute { AttributeDefinition = Stats.MaximumHealth, Value = 100 });
        var map = await gameContext.GetMapAsync(0).ConfigureAwait(false);
        var spawnArea = new MonsterSpawnArea
        {
            MonsterDefinition = monsterDefinition,
            GameMap = map!.Definition,
            SpawnTrigger = SpawnTrigger.Automatic,
            X1 = Area.X1,
            Y1 = Area.Y1,
            X2 = Area.X2,
            Y2 = Area.Y2,
            Quantity = 1,
            IsConfinedToArea = isConfined,
        };

        var intelligence = new Mock<INpcIntelligence>();
        intelligence.Setup(i => i.CanWalkOn(It.IsAny<Point>())).Returns<Point>(p => map.Terrain.AIgrid[p.X, p.Y] == 1);
        var monster = new Monster(
            spawnArea,
            monsterDefinition,
            map,
            NullDropGenerator.Instance,
            intelligence.Object,
            gameContext.PlugInManager,
            gameContext.PathFinderPool);
        monster.Initialize();
        await map.AddAsync(monster).ConfigureAwait(false);
        monster.OnSpawn();
        return monster;
    }
}
