// <copyright file="DarkRavenDurabilityTest.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Tests;

using System.Threading;
using Microsoft.Extensions.Logging.Abstractions;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.GameLogic.MiniGames;
using Moq;
using MUnique.OpenMU.AttributeSystem;
using MUnique.OpenMU.DataModel;
using MUnique.OpenMU.DataModel.Entities;
using MUnique.OpenMU.GameLogic;
using MUnique.OpenMU.GameLogic.Attributes;
using MUnique.OpenMU.GameLogic.Pet;
using MUnique.OpenMU.GameLogic.PlayerActions.Items;
using BasicModel = MUnique.OpenMU.Persistence.BasicModel;

/// <summary>
/// Tests how the durability of the dark raven wears out, and that it doesn't attack without any.
/// </summary>
[TestFixture]
public class DarkRavenDurabilityTest
{
    /// <summary>
    /// Enough for the shortest delay between two attacks, 100 ms.
    /// </summary>
    private const int FastAttackSpeed = 200;

    /// <summary>
    /// A raven without durability doesn't attack, whatever it's told to do.
    /// </summary>
    /// <param name="behaviour">The requested behaviour.</param>
    [TestCase(PetBehaviour.AttackTarget)]
    [TestCase(PetBehaviour.AttackWithOwner)]
    public async Task RavenWithoutDurabilityDoesNotAttackAsync(PetBehaviour behaviour)
    {
        var (owner, raven) = await CreateOwnerWithRavenAsync(0).ConfigureAwait(false);
        var target = CreateTarget(owner);
        owner.LastAttackedTarget.SetTarget(target.Object);

        await owner.PetCommandManager!.SetBehaviourAsync(behaviour, target.Object).ConfigureAwait(false);
        await Task.Delay(500).ConfigureAwait(false);

        Assert.That(raven.Durability, Is.Zero);
        target.Verify(t => t.AttackByAsync(It.IsAny<IAttacker>(), It.IsAny<SkillEntry?>(), It.IsAny<bool>(), It.IsAny<double>(), It.IsAny<bool?>()), Times.Never);
    }

    /// <summary>
    /// A raven attacks as long as it has durability, and stops when it runs out.
    /// </summary>
    [Test]
    public async Task RavenStopsAttackingWhenDurabilityRunsOutAsync()
    {
        const int hitsUntilBroken = 3;
        var (owner, raven) = await CreateOwnerWithRavenAsync(100).ConfigureAwait(false);
        var hits = 0;
        var target = CreateTarget(owner);
        target.Setup(t => t.AttackByAsync(It.IsAny<IAttacker>(), It.IsAny<SkillEntry?>(), It.IsAny<bool>(), It.IsAny<double>(), It.IsAny<bool?>()))
            .Callback(() =>
            {
                if (Interlocked.Increment(ref hits) == hitsUntilBroken)
                {
                    raven.Durability = 0;
                }
            });

        await owner.PetCommandManager!.SetBehaviourAsync(PetBehaviour.AttackTarget, target.Object).ConfigureAwait(false);
        await Task.Delay(2000).ConfigureAwait(false);
        owner.RemovePetCommandManager();

        Assert.That(hits, Is.EqualTo(hitsUntilBroken));
    }

    /// <summary>
    /// The durability of the raven lasts three times as long as in the original game.
    /// </summary>
    [Test]
    public async Task RavenLastsThreeTimesLongerAsync()
    {
        const float damage = 10000;
        var (owner, raven) = await CreateOwnerWithRavenAsync(100).ConfigureAwait(false);
        var originalDecrement = damage * 0.02 / (owner.GameContext.Configuration.HitsPerOneItemDurability * 800 / 564);

        await owner.DecreaseRavenDurabilityAfterHitAsync(damage).ConfigureAwait(false);

        Assert.That(100 - raven.Durability, Is.EqualTo(originalDecrement / 3).Within(0.0001));
        Assert.That(originalDecrement, Is.GreaterThan(0));
    }

    /// <summary>
    /// A raven, which already attacks when its owner enters the chaos castle, pauses there and goes on afterwards.
    /// </summary>
    [Test]
    public async Task RavenPausesInChaosCastleAsync()
    {
        var (owner, _) = await CreateOwnerWithRavenAsync(100).ConfigureAwait(false);
        var hits = 0;
        var target = CreateTarget(owner);
        target.Setup(t => t.AttackByAsync(It.IsAny<IAttacker>(), It.IsAny<SkillEntry?>(), It.IsAny<bool>(), It.IsAny<double>(), It.IsAny<bool?>()))
            .Callback(() => Interlocked.Increment(ref hits));
        await owner.PetCommandManager!.SetBehaviourAsync(PetBehaviour.AttackTarget, target.Object).ConfigureAwait(false);
        await Task.Delay(500).ConfigureAwait(false);
        Assert.That(hits, Is.GreaterThan(0));

        owner.CurrentMiniGame = CreateChaosCastle();
        await Task.Delay(300).ConfigureAwait(false);
        var hitsAtEntrance = hits;
        await Task.Delay(700).ConfigureAwait(false);
        Assert.That(hits, Is.EqualTo(hitsAtEntrance));

        owner.CurrentMiniGame = null;
        await Task.Delay(500).ConfigureAwait(false);
        owner.RemovePetCommandManager();
        Assert.That(hits, Is.GreaterThan(hitsAtEntrance));
    }

    /// <summary>
    /// A raven doesn't follow commands to attack in the chaos castle.
    /// </summary>
    /// <param name="behaviour">The requested behaviour.</param>
    [TestCase(PetBehaviour.AttackTarget)]
    [TestCase(PetBehaviour.AttackWithOwner)]
    public async Task RavenIgnoresCommandsInChaosCastleAsync(PetBehaviour behaviour)
    {
        var (owner, _) = await CreateOwnerWithRavenAsync(100).ConfigureAwait(false);
        var target = CreateTarget(owner);
        owner.LastAttackedTarget.SetTarget(target.Object);
        owner.CurrentMiniGame = CreateChaosCastle();

        await owner.PetCommandManager!.SetBehaviourAsync(behaviour, target.Object).ConfigureAwait(false);
        await Task.Delay(500).ConfigureAwait(false);

        target.Verify(t => t.AttackByAsync(It.IsAny<IAttacker>(), It.IsAny<SkillEntry?>(), It.IsAny<bool>(), It.IsAny<double>(), It.IsAny<bool?>()), Times.Never);
    }

    /// <summary>
    /// A raven, which was sent to attack in the safezone, attacks outside of it, and stops when its owner returns until
    /// the next command. With a running MU Helper, which gives its command only once, it goes on.
    /// </summary>
    /// <param name="isHelperRunning">If set to <c>true</c>, the MU Helper of the owner is running.</param>
    [TestCase(false)]
    [TestCase(true)]
    public async Task RavenStopsWhenItsOwnerReturnsToTheSafezoneAsync(bool isHelperRunning)
    {
        var (owner, _) = await CreateOwnerWithRavenAsync(100).ConfigureAwait(false);
        if (isHelperRunning)
        {
            owner.Attributes!.AddElement(new SimpleElement(1, AggregateType.AddRaw), Stats.IsMuHelperActive);
        }

        var hits = 0;
        var target = CreateTarget(owner);
        target.Setup(t => t.AttackByAsync(It.IsAny<IAttacker>(), It.IsAny<SkillEntry?>(), It.IsAny<bool>(), It.IsAny<double>(), It.IsAny<bool?>()))
            .Callback(() => Interlocked.Increment(ref hits));
        void SetSafezone(bool isSafe) => owner.CurrentMap!.Terrain.ApplyTerrainAttribute(owner.Position.X, owner.Position.Y, TerrainAttributeType.Safezone, isSafe);

        SetSafezone(true);
        await owner.PetCommandManager!.SetBehaviourAsync(PetBehaviour.AttackTarget, target.Object).ConfigureAwait(false);
        await Task.Delay(400).ConfigureAwait(false);
        Assert.That(hits, Is.Zero);

        SetSafezone(false);
        await Task.Delay(500).ConfigureAwait(false);
        Assert.That(hits, Is.GreaterThan(0));

        SetSafezone(true);
        await Task.Delay(500).ConfigureAwait(false);
        var hitsAtReturn = hits;
        SetSafezone(false);
        await Task.Delay(700).ConfigureAwait(false);
        var hitsAfterwards = hits;
        owner.RemovePetCommandManager();

        Assert.That(hitsAfterwards, isHelperRunning ? Is.GreaterThan(hitsAtReturn) : Is.EqualTo(hitsAtReturn));
    }

    private static ChaosCastleContext CreateChaosCastle()
    {
        var gameContext = new Mock<IGameContext>();
        gameContext.SetupGet(c => c.LoggerFactory).Returns(NullLoggerFactory.Instance);
        gameContext.SetupGet(c => c.DropGenerator).Returns(NullDropGenerator.Instance);
        var mapInitializer = new Mock<IMapInitializer>();
        mapInitializer.Setup(m => m.CreateGameMap(It.IsAny<GameMapDefinition>()))
            .Returns<GameMapDefinition>(map => new GameMap(map, TimeSpan.FromMinutes(1), 16));
        var definition = new Mock<MiniGameDefinition>();
        definition.SetupGet(d => d.Rewards).Returns(new List<MiniGameReward>());
        definition.SetupGet(d => d.SpawnWaves).Returns(new List<MiniGameSpawnWave>());
        definition.SetupGet(d => d.Entrance).Returns(new ExitGate { Map = new BasicModel.GameMapDefinition { Number = 18 } });
        definition.Object.Type = MiniGameType.ChaosCastle;
        return new ChaosCastleContext(new MiniGameMapKey(18, 1, string.Empty), definition.Object, gameContext.Object, mapInitializer.Object);
    }

    private static Mock<IAttackable> CreateTarget(Player owner)
    {
        var target = new Mock<IAttackable>();
        target.Setup(t => t.IsAlive).Returns(true);
        target.Setup(t => t.Position).Returns(owner.Position);
        target.Setup(t => t.CurrentMap).Returns(owner.CurrentMap);
        return target;
    }

    private static async ValueTask<(Player Owner, Item Raven)> CreateOwnerWithRavenAsync(double durability)
    {
        var owner = await PlayerTestHelper.CreatePlayerAsync().ConfigureAwait(false);
        owner.GameContext.Configuration.HitsPerOneItemDurability = 564;
        owner.Attributes!.AddElement(new SimpleElement(FastAttackSpeed, AggregateType.AddRaw), Stats.RavenAttackSpeed);
        Assert.That(owner.IsAtSafezone(), Is.False);

        var raven = new BasicModel.Item
        {
            Definition = new BasicModel.ItemDefinition
            {
                Group = 13,
                Number = 5,
                ItemSlot = new BasicModel.ItemSlotType(),
                Width = 1,
                Height = 1,
                Durability = 255,
                PetExperienceFormula = "level * 100",
            },
            Durability = durability,
        };
        await owner.Inventory!.AddItemAsync(InventoryConstants.RightHandSlot, raven).ConfigureAwait(false);
        return (owner, raven);
    }
}
