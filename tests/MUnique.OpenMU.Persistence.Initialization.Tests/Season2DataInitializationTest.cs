// <copyright file="Season2DataInitializationTest.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Tests;

using Microsoft.Extensions.Logging.Abstractions;
using MUnique.OpenMU.AttributeSystem;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.DataModel.Configuration.Items;
using MUnique.OpenMU.DataModel.Entities;
using MUnique.OpenMU.GameLogic;
using MUnique.OpenMU.GameLogic.PlayerShopCurrencies;
using MUnique.OpenMU.GameLogic.Crywolf;
using MUnique.OpenMU.GameLogic.Attributes;
using MUnique.OpenMU.GameLogic.PlugIns.PeriodicTasks;
using MUnique.OpenMU.Persistence.Initialization.Updates;
using MUnique.OpenMU.Persistence.InMemory;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// Tests the data initialization of Season 2.
/// </summary>
[TestFixture]
internal class Season2DataInitializationTest
{
    private GameConfiguration _gameConfiguration = null!;

    private InMemoryPersistenceContextProvider _contextProvider = null!;

    /// <summary>
    /// Creates the initial data of Season 2 once for all tests.
    /// </summary>
    [OneTimeSetUp]
    public async Task SetUpAsync()
    {
        this._contextProvider = new InMemoryPersistenceContextProvider();
        IDataInitializationPlugIn dataInitialization = new VersionSeason2.DataInitialization(this._contextProvider, new NullLoggerFactory());
        await dataInitialization.CreateInitialDataAsync(1, true).ConfigureAwait(false);
        using var context = this._contextProvider.CreateNewContext();
        this._gameConfiguration = (await context.GetAsync<GameConfiguration>().ConfigureAwait(false)).First();
    }

    /// <summary>
    /// Tests that no content which was introduced after Season 2 is active.
    /// </summary>
    [Test]
    public void ContentOfLaterVersionsIsInactive()
    {
        Assert.Multiple(() =>
        {
            // The duel arena is the exception: only duels lead there, when an admin activates its plug-in.
            Assert.That(this._gameConfiguration.Maps.Where(m => m.IsActive && m.IntroducedIn > GameVersion.Season2 && m.Number != 64).Select(m => m.Name.ToString()), Is.Empty);
            Assert.That(this._gameConfiguration.CharacterClasses.Where(c => c.IsActive && c.IntroducedIn > GameVersion.Season2).Select(c => c.Name.ToString()), Is.Empty);
            Assert.That(this._gameConfiguration.Monsters.Where(m => m.IsActive && m.IntroducedIn > GameVersion.Season2 && m.Number is not (>= 549 and <= 556)).Select(m => m.Designation.ToString()), Is.Empty);
            Assert.That(this._gameConfiguration.Items.Where(i => i.IsActive && i.IntroducedIn > GameVersion.Season2 && !IsLevel380Item(i)).Select(i => i.Name.ToString()), Is.Empty);
            Assert.That(this._gameConfiguration.MiniGameDefinitions.Where(m => m.IsActive && m.IntroducedIn > GameVersion.Season2).Select(m => m.Name.ToString()), Is.Empty);
        });
    }

    /// <summary>
    /// Tests that the events of the master level are inactive: they are no content of Season 2, and a character of
    /// the third class enters the normal events by its level.
    /// </summary>
    /// <param name="type">The type of the event.</param>
    /// <param name="level">The level of the event.</param>
    [TestCase(MiniGameType.BloodCastle, 8)]
    [TestCase(MiniGameType.DevilSquare, 7)]
    [TestCase(MiniGameType.ChaosCastle, 7)]
    public void EventsOfMasterLevelAreInactive(MiniGameType type, int level)
    {
        var definition = this._gameConfiguration.MiniGameDefinitions.Single(m => m.Type == type && m.GameLevel == level);
        Assert.That(definition.IsActive, Is.False);
    }

    /// <summary>
    /// Tests that the normal events are active for every level up to the maximum level, so that a character of the
    /// third class finds the bracket of its level, e.g. Blood Castle 2 for the level 103.
    /// </summary>
    /// <param name="type">The type of the event.</param>
    /// <param name="levels">The number of normal levels of the event.</param>
    [TestCase(MiniGameType.BloodCastle, 7)]
    [TestCase(MiniGameType.DevilSquare, 6)]
    [TestCase(MiniGameType.ChaosCastle, 6)]
    public void NormalEventsAreActive(MiniGameType type, int levels)
    {
        var definitions = this._gameConfiguration.MiniGameDefinitions.Where(m => m.Type == type && m.IsActive).ToList();
        Assert.Multiple(() =>
        {
            Assert.That(definitions.Select(d => d.GameLevel), Is.EquivalentTo(Enumerable.Range(1, levels)));
            Assert.That(definitions.Select(d => d.RequiresMasterClass), Is.All.False);
            Assert.That(definitions.Max(d => d.MaximumCharacterLevel), Is.EqualTo(400));
            Assert.That(definitions.Max(d => d.MaximumSpecialCharacterLevel), Is.EqualTo(400));
        });
        if (type == MiniGameType.BloodCastle)
        {
            var bloodCastle2 = definitions.Single(d => d.GameLevel == 2);
            Assert.That((bloodCastle2.MinimumCharacterLevel, bloodCastle2.MaximumCharacterLevel, bloodCastle2.TicketItemLevel), Is.EqualTo((81, 130, 2)));
        }
    }

    /// <summary>
    /// Tests that neither the merchants nor the event rewards give the tickets of the events of the master level
    /// (Invisibility Cloak +8, Devil's Invitation +7).
    /// </summary>
    [Test]
    public void TicketsOfMasterLevelAreNotSoldNorRewarded()
    {
        var masterTickets = UpdateSeason2MasterEventsPlugIn.GetMasterTickets(this._gameConfiguration);
        var storeItems = this._gameConfiguration.Monsters.Where(m => m.MerchantStore is not null).SelectMany(m => m.MerchantStore!.Items).ToList();
        var rewardGroups = this._gameConfiguration.MiniGameDefinitions.Where(m => m.IsActive).SelectMany(m => m.Rewards).Select(r => r.ItemReward).OfType<DropItemGroup>().ToList();
        Assert.Multiple(() =>
        {
            Assert.That(masterTickets.Select(t => (t.Item.Group, t.Item.Number, t.Level)), Is.EquivalentTo(new (byte, short, byte)[] { (13, 18, 8), (14, 19, 7) }));
            Assert.That(storeItems.Where(i => masterTickets.Contains((i.Definition!, i.Level))).Select(i => i.ToString()), Is.Empty);
            Assert.That(storeItems.Any(i => i.Definition is { Group: 13, Number: 18 } && i.Level == 7), Is.True, "The Invisibility Cloak +7 is sold.");
            Assert.That(storeItems.Any(i => i.Definition is { Group: 14, Number: 19 } && i.Level == 6), Is.True, "The Devil's Invitation +6 is sold.");
            Assert.That(rewardGroups.Where(g => g.PossibleItems.Any(i => masterTickets.Contains((i, g.ItemLevel ?? 0)))).Select(g => g.Description.ToString()), Is.Empty);
            Assert.That(this._gameConfiguration.DropItemGroups.Where(IsMasterTicketIngredientDrop).Select(g => g.Description.ToString()), Is.Empty);
            Assert.That(
                this._gameConfiguration.DropItemGroups.Where(g => g.ItemLevel == 7 && g.PossibleItems.Any(i => i is { Group: 13, Number: 16 })).Select(g => g.MaximumMonsterLevel),
                Is.Not.Empty.And.All.Matches<byte?>(max => max is null or >= 150),
                "The Scroll of Archangel +7 drops from the monsters which dropped the +8.");
        });
    }

    /// <summary>
    /// Tests that the illusion temple is switched off, with its schedule, its NPC and its items, that no monster drop
    /// and no event reward gives one of these items, and that the update does the same for an existing database.
    /// </summary>
    [Test]
    public void IllusionTempleIsInactive()
    {
        var temples = this._gameConfiguration.MiniGameDefinitions.Where(d => d.Type == MiniGameType.IllusionTemple).ToList();
        var items = this._gameConfiguration.Items.Where(i => i.Group == 13 && UpdateSeason2NoIllusionTemplePlugIn.ItemNumbers.Contains(i.Number)).ToList();
        var mirage = this._gameConfiguration.Monsters.Single(m => m.Number == 385);
        var schedule = this._gameConfiguration.PlugInConfigurations.Single(c => c.TypeId == typeof(IllusionTempleStartPlugIn).GUID);
        var dropGenerator = new DefaultDropGenerator(this._gameConfiguration, Rand.GetRandomizer());
        AssertInactive();

        temples.ForEach(t => t.IsActive = true);
        items.ForEach(i => i.IsActive = true);
        mirage.IsActive = true;
        schedule.IsActive = true;
        UpdateSeason2NoIllusionTemplePlugIn.DeactivateIllusionTemple(this._gameConfiguration);
        AssertInactive();

        void AssertInactive()
        {
            Assert.Multiple(() =>
            {
                Assert.That(temples, Has.Count.EqualTo(6));
                Assert.That(temples.Select(t => t.IsActive), Is.All.False);
                Assert.That(items, Has.Count.EqualTo(4));
                Assert.That(items.Select(i => i.IsActive), Is.All.False);
                Assert.That(mirage.IsActive, Is.False);
                Assert.That(schedule.IsActive, Is.False);
                var groups = this._gameConfiguration.DropItemGroups.Where(g => g.PossibleItems.Any(items.Contains)).ToList();
                Assert.That(groups, Is.Not.Empty);
                Assert.That(groups.SelectMany(g => Enumerable.Range(0, 20).Select(_ => dropGenerator.GenerateItemDrop(g)?.Definition)).Where(d => d is not null && items.Contains(d)), Is.Empty);
            });
        }
    }

    /// <summary>
    /// Tests that WCoin (C) is allowed in stores and trades, that a lost Crywolf battle only lowers the success rate of the
    /// chaos machine, and that the update keeps the other values of a customized configuration.
    /// </summary>
    /// <param name="state">The state of the configurations before the update.</param>
    [TestCase("initialized")]
    [TestCase("customized")]
    [TestCase("empty")]
    [TestCase("missing")]
    public void ShopCoinsAndCrywolfPenaltyAreActive(string state)
    {
        var configurations = this._gameConfiguration.PlugInConfigurations;
        var shop = configurations.Single(c => c.TypeId == typeof(PlayerShopCurrenciesFeaturePlugIn).GUID);
        var crywolf = configurations.Single(c => c.TypeId == typeof(CrywolfPlugIn).GUID);
        var handler = PlainConfigurationReferenceHandler.Instance;
        switch (state)
        {
            case "customized":
                shop.IsActive = false;
                shop.SetConfiguration(new PlayerShopCurrenciesConfiguration { MaximumCoinAmount = 77 }, handler);
                crywolf.SetConfiguration(new CrywolfEventDefinition { ChaosRateBenefit = 9, StartTimes = [new TimeOnly(21, 15)] }, handler);
                break;
            case "empty":
                shop.CustomConfiguration = null;
                crywolf.CustomConfiguration = null;
                break;
            case "missing":
                configurations.Remove(shop);
                configurations.Remove(crywolf);
                break;
        }

        if (state != "initialized")
        {
            using var context = this._contextProvider.CreateNewContext(this._gameConfiguration);
            UpdateSeason2ShopCoinsAndCrywolfPenaltyPlugIn.ActivateCoinsAndPenalty(context, this._gameConfiguration);
        }

        shop = configurations.Single(c => c.TypeId == typeof(PlayerShopCurrenciesFeaturePlugIn).GUID);
        crywolf = configurations.Single(c => c.TypeId == typeof(CrywolfPlugIn).GUID);
        var definition = crywolf.GetConfiguration<CrywolfEventDefinition>(handler)!;
        var shopJson = System.Text.Json.Nodes.JsonNode.Parse(shop.CustomConfiguration!)!;
        Assert.Multiple(() =>
        {
            Assert.That(shop.IsActive, Is.True);
            Assert.That(crywolf.IsActive, Is.True);
            Assert.That((bool)shopJson["IsWCoinCAllowed"]!, Is.True);
            Assert.That((bool)shopJson["IsWCoinPAllowed"]!, Is.False);
            Assert.That(definition.IsPenaltyActive, Is.True);
            Assert.That(definition.ChaosRatePenalty, Is.EqualTo(10));
            Assert.That(definition.JewelDropPenaltyPercentage, Is.EqualTo(100));
            Assert.That(definition.ExperiencePenaltyPercentage, Is.EqualTo(100));
            if (state == "customized")
            {
                Assert.That((int)shopJson["MaximumCoinAmount"]!, Is.EqualTo(77));
                Assert.That(definition.ChaosRateBenefit, Is.EqualTo(9));
                Assert.That(definition.StartTimes, Is.EqualTo(new[] { new TimeOnly(21, 15) }));
            }
        });
    }

    /// <summary>
    /// Tests that the bosses have their stats and are immune to poison, that beginners and quests keep their monsters, and
    /// that applying the update a second time doesn't add the rewards again.
    /// </summary>
    [Test]
    public void BossesAreStrong()
    {
        using var context = this._contextProvider.CreateNewContext(this._gameConfiguration);
        UpdateSeason2BossStrengthPlugIn.StrengthenBosses(context, this._gameConfiguration);
        Assert.Multiple(() =>
        {
            foreach (var correction in UpdateSeason2BossStrengthPlugIn.Corrections)
            {
                var monster = this._gameConfiguration.Monsters.Single(m => m.Number == correction.Number);
                Assert.That((int)monster[Stats.MaximumHealth], Is.EqualTo(correction.MaximumHealth), monster.Designation.ToString());
                Assert.That(monster[Stats.AttackRatePvm], Is.EqualTo(correction.AttackRate), monster.Designation.ToString());
                Assert.That(monster[Stats.PoisonResistance], Is.EqualTo(255), monster.Designation.ToString());
            }

            // Golden Budge Dragon, Golden Goblin, Gorgon, Ice Queen and Balrog
            foreach (var number in new short[] { 43, 78, 18, 25, 38 })
            {
                Assert.That(this._gameConfiguration.Monsters.Single(m => m.Number == number)[Stats.MaximumHealth], Is.LessThan(10000));
            }

            foreach (var number in UpdateSeason2BossStrengthPlugIn.RewardBosses)
            {
                var groups = this._gameConfiguration.Monsters.Single(m => m.Number == number).DropItemGroups;
                Assert.That(groups.Where(g => g.ItemType == SpecialItemType.RandomItem).Select(g => g.PossibleItems.Count), Is.EquivalentTo(new[] { 1, 9, 7, 5, 4 }), "Lucky coins, packs of jewels, custom jewels, talismans of the third and second wings");
                Assert.That(groups.Where(g => g.Chance < 1).Sum(g => g.Chance), Is.EqualTo(1.0).Within(0.0000001));
                Assert.That(groups.Count(g => g.ItemType == SpecialItemType.Ancient), Is.EqualTo(number == 349 ? 0 : 1));
                var excellents = groups.Where(g => g is { ItemType: SpecialItemType.Excellent, Chance: >= 1 }).ToList();
                Assert.That(excellents, Has.Count.EqualTo(number == 275 ? 2 : 1));
                foreach (var item in excellents.SelectMany(g => g.PossibleItems))
                {
                    Assert.That(item.Requirements.Any(q => q.Attribute == Stats.Level && q.MinimumValue == 380), Is.True, item.Name.ToString());
                    Assert.That(item.MaximumSockets, Is.Zero, item.Name.ToString());
                }

                Assert.That(excellents.Select(g => g.PossibleItems.Count), Is.All.EqualTo(29));
            }
        });
    }

    /// <summary>
    /// Tests the guaranteed drops of the invasion monsters: packed jewels of Red Dragon (10) and White Wizard (20), and boxes
    /// of Kundun of the golden monsters.
    /// </summary>
    /// <param name="number">The number of the monster.</param>
    /// <param name="levels">The levels of the dropped items.</param>
    [TestCase(44, 0)]
    [TestCase(135, 1)]
    [TestCase(54, 8)]
    [TestCase(81, 9)]
    [TestCase(83, 10)]
    [TestCase(79, 9, 10, 10)]
    [TestCase(78, 8)]
    [TestCase(53, 9)]
    [TestCase(80, 11)]
    [TestCase(82, 12)]
    public void InvasionMonsterDropsReward(int number, params int[] levels)
    {
        var monster = this._gameConfiguration.Monsters.Single(m => m.Number == number);
        var generator = new DefaultDropGenerator(this._gameConfiguration, Rand.GetRandomizer());
        Assert.That(monster.NumberOfMaximumItemDrops, Is.EqualTo(levels.Length));
        for (var i = 0; i < 200; i++)
        {
            var items = monster.DropItemGroups.Where(g => g.Chance >= 1).Select(generator.GenerateItemDrop).ToList();
            Assert.That(items.Select(item => (int)item!.Level), Is.EquivalentTo(levels));
            var expected = number is 44 or 135 ? UpdateSeason2BossStrengthPlugIn.PackedJewels : [(14, 11)];
            Assert.That(items.All(item => expected.Contains((item!.Definition!.Group, item.Definition.Number))), Is.True);
        }
    }

    /// <summary>
    /// Tests that the bosses keep 70 percent of their health and everything else, and that the hands of Maya drop nothing
    /// while Nightmare keeps its rewards.
    /// </summary>
    [Test]
    public async Task BossesHaveLessHealthAndMayaHandsDropNothingAsync()
    {
        using var context = this._contextProvider.CreateNewContext(this._gameConfiguration);
        MonsterDefinition Monster(short number) => this._gameConfiguration.Monsters.Single(m => m.Number == number);
        foreach (var correction in UpdateSeason2BossStrengthPlugIn.Corrections)
        {
            correction.ApplyTo(context, this._gameConfiguration);
        }

        foreach (var number in UpdateSeason2BossBalancePlugIn.MayaHands)
        {
            Monster(number).NumberOfMaximumItemDrops = 3;
        }

        var goblinHealth = Monster(78)[Stats.MaximumHealth];

        await UpdateSeason2BossBalancePlugIn.BalanceBossesAsync(context, this._gameConfiguration).ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            foreach (var correction in UpdateSeason2BossStrengthPlugIn.Corrections)
            {
                var boss = Monster(correction.Number);
                Assert.That(boss[Stats.MaximumHealth], Is.EqualTo(correction.MaximumHealth!.Value * 0.7).Within(100), boss.Designation.ToString());
                Assert.That(boss[Stats.MaximumPhysBaseDmg], Is.EqualTo(correction.MaximumPhysicalDamage), boss.Designation.ToString());
            }

            Assert.That(Monster(78)[Stats.MaximumHealth], Is.EqualTo(goblinHealth), "Golden Goblin");
            Assert.That(Monster(361).NumberOfMaximumItemDrops, Is.EqualTo(5), "Nightmare");
            Assert.That(UpdateSeason2BossBalancePlugIn.MayaHands.Select(number => (int)Monster(number).NumberOfMaximumItemDrops), Is.All.Zero, "Hands of Maya");
        });
    }

    /// <summary>
    /// Tests that only Nightmare loses another 30 percent of its current health.
    /// </summary>
    [Test]
    public void NightmareHasLessHealth()
    {
        var health = this._gameConfiguration.Monsters
            .SelectMany(m => m.Attributes.Where(a => a.AttributeDefinition?.Id == Stats.MaximumHealth.Id).Select(a => (m.Number, Attribute: a, Before: a.Value)))
            .ToList();
        var nightmare = health.Single(h => h.Number == UpdateSeason2NightmareHealthPlugIn.NightmareNumber);
        nightmare.Attribute.Value = 700_000_000;

        UpdateSeason2NightmareHealthPlugIn.LowerHealth(this._gameConfiguration);

        Assert.That(nightmare.Attribute.Value, Is.EqualTo(490_000_000).Within(100));
        Assert.That(health.Where(h => h.Number != nightmare.Number).All(h => h.Attribute.Value.Equals(h.Before)), Is.True);
    }

    /// <summary>
    /// Tests that Nightmare gets the defense of Kundun and keeps its health.
    /// </summary>
    [Test]
    public void NightmareHasTheDefenseOfKundun()
    {
        using var context = this._contextProvider.CreateNewContext(this._gameConfiguration);
        MonsterDefinition Monster(short number) => this._gameConfiguration.Monsters.Single(m => m.Number == number);
        var nightmare = Monster(UpdateSeason2NightmareHealthPlugIn.NightmareNumber);
        var health = nightmare[Stats.MaximumHealth];
        nightmare.Attributes.Single(a => a.AttributeDefinition?.Id == Stats.DefenseBase.Id).Value = 7500;

        UpdateSeason2NightmareDefensePlugIn.LowerDefense(context, this._gameConfiguration);

        Assert.That(nightmare[Stats.DefenseBase], Is.EqualTo(Monster(275)[Stats.DefenseBase]));
        Assert.That(nightmare[Stats.MaximumHealth], Is.EqualTo(health));
    }

    /// <summary>
    /// Tests that a database without the attribute of the daily reward gets it, once.
    /// </summary>
    [Test]
    public void MissingStatsAreAdded()
    {
        using var context = this._contextProvider.CreateNewContext(this._gameConfiguration);
        var attributes = this._gameConfiguration.Attributes;
        var count = attributes.Count;
        attributes.Remove(attributes.Single(a => a == Stats.DailyRewardLastClaimDay));

        var update = new UpdateSeason2MissingStatsPlugIn();
        update.AddMissingStats(context, this._gameConfiguration);
        update.AddMissingStats(context, this._gameConfiguration);

        Assert.That(attributes.Count(a => a == Stats.DailyRewardLastClaimDay), Is.EqualTo(1));
        Assert.That(attributes, Has.Count.EqualTo(count));
    }

    /// <summary>
    /// Tests that monsters don't drop items of level 380 or more at random, while the bosses keep them, and that no
    /// ancient item gets lost by that.
    /// </summary>
    [Test]
    public async Task Level380ItemsAreOnlyRewardsAsync()
    {
        using var context = this._contextProvider.CreateNewContext(this._gameConfiguration);
        static bool IsHighLevel(ItemDefinition item) => item.Requirements.Any(r => r.Attribute == Stats.Level && r.MinimumValue >= 380);
        var highLevelItems = this._gameConfiguration.Items.Where(IsHighLevel).ToList();
        foreach (var item in highLevelItems.Where(i => i.Group < 12))
        {
            item.DropsFromMonsters = true;
        }

        var others = this._gameConfiguration.Items.Count(i => i.DropsFromMonsters && !IsHighLevel(i));
        await UpdateSeason2BossBalancePlugIn.BalanceBossesAsync(context, this._gameConfiguration).ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(highLevelItems, Has.Count.GreaterThan(29));
            Assert.That(highLevelItems.Where(i => i.DropsFromMonsters), Is.Empty);
            Assert.That(this._gameConfiguration.Items.Count(i => i.DropsFromMonsters), Is.EqualTo(others));
            Assert.That(highLevelItems.Where(i => i.PossibleItemSetGroups.Any(g => g.Options?.PossibleOptions.Any(o => o.OptionType == ItemOptionTypes.AncientOption) ?? false)), Is.Empty);
            var sources = this._gameConfiguration.DropItemGroups.Where(g => g.PossibleItems.Any(IsHighLevel)).ToList();
            Assert.That(this._gameConfiguration.Monsters.Where(m => m.DropItemGroups.Any(sources.Contains)).Select(m => m.Number), Is.EquivalentTo(UpdateSeason2BossStrengthPlugIn.RewardBosses));
            Assert.That(this._gameConfiguration.Maps.Where(m => m.DropItemGroups.Any(sources.Contains)), Is.Empty);
        });
    }

    /// <summary>
    /// Tests that only the bosses with their own drops by chance do without the drops of the map.
    /// </summary>
    [Test]
    public void OnlyBossesDropNothingOfTheMap()
    {
        const short DoppelgangerFinalChest = 542; // Of season 6, this event is inactive.
        var monsters = this._gameConfiguration.Monsters.Where(m => m.DropItemGroups.Where(g => g.Chance < 1).Sum(g => g.Chance) > 0.999).Select(m => m.Number).Except([DoppelgangerFinalChest]);
        Assert.That(monsters, Is.EquivalentTo(UpdateSeason2BossStrengthPlugIn.RewardBosses));
    }

    /// <summary>
    /// Tests that the update removes the events of the master level from a database which version 1 of the update
    /// activated, with the tickets which the merchants sold and the event rewards gave, and that it changes nothing
    /// when it's applied a second time.
    /// </summary>
    [Test]
    public async Task UpdateRemovesEventsOfMasterLevelAsync()
    {
        using var context = this._contextProvider.CreateNewContext(this._gameConfiguration);
        var definitions = this._gameConfiguration.MiniGameDefinitions.Where(UpdateSeason2MasterEventsPlugIn.IsMasterEvent).ToList();
        var maps = definitions.Select(d => d.Entrance?.Map).OfType<GameMapDefinition>().Where(m => m.IntroducedIn > GameVersion.Season2).ToList();
        var monsters = definitions
            .SelectMany(d => (d.Entrance?.Map?.MonsterSpawns.Select(s => s.MonsterDefinition) ?? []).Concat(d.ChangeEvents.Select(e => e.TargetDefinition)))
            .OfType<MonsterDefinition>()
            .Where(m => m.IntroducedIn > GameVersion.Season2 && m.Number is not (>= 549 and <= 556))
            .ToList();

        // The state of version 1: the events, maps and monsters are active, the merchant sells their tickets and the
        // rewards of devil square give them.
        definitions.ForEach(d => d.IsActive = true);
        maps.ForEach(m => m.IsActive = true);
        monsters.ForEach(m => m.IsActive = true);
        var cloak = this._gameConfiguration.Items.Single(i => i is { Group: 13, Number: 18 });
        var invitation = this._gameConfiguration.Items.Single(i => i is { Group: 14, Number: 19 });
        var store = this._gameConfiguration.Monsters.Single(m => m.Number == 244).MerchantStore!;
        foreach (var (definition, level) in new[] { (cloak, (byte)8), (invitation, (byte)7) })
        {
            var item = context.CreateNew<Item>();
            item.Definition = definition;
            item.Level = level;
            item.Durability = 1;
            store.Items.Add(item);
        }

        var rewardGroup = this._gameConfiguration.MiniGameDefinitions
            .Where(d => d is { Type: MiniGameType.DevilSquare, GameLevel: 6 })
            .SelectMany(d => d.Rewards)
            .Select(r => r.ItemReward)
            .OfType<DropItemGroup>()
            .First(g => g.PossibleItems.Count == 1 && g.PossibleItems.Single() == invitation);
        rewardGroup.ItemLevel = 7;
        var storeCount = store.Items.Count;
        var scroll = this._gameConfiguration.Items.Single(i => i is { Group: 13, Number: 16 });
        var scroll7 = this._gameConfiguration.DropItemGroups.First(g => g.ItemLevel == 7 && g.PossibleItems.Contains(scroll));
        scroll7.MaximumMonsterLevel = 101;
        var scroll8 = context.CreateNew<DropItemGroup>();
        scroll8.ItemLevel = 8;
        scroll8.Chance = 0.005;
        scroll8.MinimumMonsterLevel = 102;
        scroll8.MaximumMonsterLevel = 150;
        scroll8.PossibleItems.Add(scroll);
        this._gameConfiguration.DropItemGroups.Add(scroll8);
        var lorencia = this._gameConfiguration.Maps.Single(m => m.Number == 0);
        lorencia.DropItemGroups.Add(scroll8);

        await UpdateSeason2MasterEventsPlugIn.RemoveMasterEventsAsync(context, this._gameConfiguration).ConfigureAwait(false);
        await UpdateSeason2MasterEventsPlugIn.RemoveMasterEventsAsync(context, this._gameConfiguration).ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(definitions.Select(d => d.IsActive), Is.All.False);
            Assert.That(maps, Is.Not.Empty);
            Assert.That(maps.Select(m => m.IsActive), Is.All.False);
            Assert.That(monsters, Is.Not.Empty);
            Assert.That(monsters.Where(m => m.IsActive).Select(m => m.Designation.ToString()), Is.Empty);
            Assert.That(store.Items, Has.Count.EqualTo(storeCount - 2));
            Assert.That(store.Items.Any(i => (i.Definition == cloak && i.Level == 8) || (i.Definition == invitation && i.Level == 7)), Is.False);
            Assert.That(rewardGroup.ItemLevel, Is.EqualTo(6));
            Assert.That(this._gameConfiguration.DropItemGroups, Does.Not.Contain(scroll8));
            Assert.That(lorencia.DropItemGroups, Does.Not.Contain(scroll8));
            Assert.That(scroll7.MaximumMonsterLevel, Is.EqualTo(150));
            Assert.That(this._gameConfiguration.MiniGameDefinitions.Where(d => d.Type == MiniGameType.BloodCastle && d.IsActive).Select(d => d.GameLevel), Is.EquivalentTo(Enumerable.Range(1, 7)));
        });

        this.ContentOfLaterVersionsIsInactive();
    }

    /// <summary>
    /// Tests that the content of Season 2 and of earlier versions stays active.
    /// </summary>
    [Test]
    public void ContentUpToSeason2IsActive()
    {
        Assert.Multiple(() =>
        {
            Assert.That(this._gameConfiguration.Maps.Where(m => !m.IsActive && m.IntroducedIn is > GameVersion.Unknown and <= GameVersion.Season2).Select(m => m.Name.ToString()), Is.Empty);
            Assert.That(this._gameConfiguration.CharacterClasses.Where(c => !c.IsActive && c.IntroducedIn is > GameVersion.Unknown and <= GameVersion.Season2).Select(c => c.Name.ToString()), Is.Empty);
            Assert.That(this._gameConfiguration.Maps.Single(m => m.Number == 37).IsActive, Is.True, "Kanturu was introduced in Season 2.");
            Assert.That(this._gameConfiguration.CharacterClasses.Single(c => c.Number == 20).IsActive, Is.False, "The summoner was introduced in Season 3.");
        });
    }

    /// <summary>
    /// Tests that the items of level 380 of later seasons are active as exception, if a class of Season 2 can wear them,
    /// and that the third wings and the items of harmony are active.
    /// </summary>
    [Test]
    public void Level380ItemsThirdWingsAndHarmonyAreActive()
    {
        bool IsActive(byte group, short number) => this._gameConfiguration.Items.Single(i => i.Group == group && i.Number == number).IsActive;
        Assert.Multiple(() =>
        {
            Assert.That(IsActive(0, 26), Is.True, "Flamberge");
            Assert.That(IsActive(0, 28), Is.True, "Imperial Sword");
            Assert.That(IsActive(5, 31), Is.True, "Imperial Staff");
            Assert.That(IsActive(12, 36), Is.True, "Wing of Storm");
            Assert.That(IsActive(12, 40), Is.True, "Cape of Emperor");
            Assert.That(IsActive(14, 41), Is.True, "Gemstone");
            Assert.That(IsActive(14, 42), Is.True, "Jewel of Harmony");
            Assert.That(IsActive(14, 43), Is.True, "Lower refine stone");
            Assert.That(IsActive(5, 19), Is.False, "Storm Blitz Stick of the summoner");
            Assert.That(IsActive(12, 50), Is.False, "Cape of Overrule of the rage fighter");
            Assert.That(
                this._gameConfiguration.Items.Where(i => i.IsActive && IsLevel380Item(i) && !i.QualifiedCharacters.Any(c => c.IsActive)).Select(i => i.Name.ToString()),
                Is.Empty);
        });
    }

    /// <summary>
    /// Tests that a kill gives at most one level, because the season 6 client logs out when it receives several level ups at once.
    /// </summary>
    [Test]
    public void ExperienceDoesNotOverflowToSeveralLevels()
    {
        Assert.That(this._gameConfiguration.PreventExperienceOverflow, Is.True);
    }

    /// <summary>
    /// Tests that no skill requires a character level, so that skills can be used right after a reset,
    /// and that the energy requirements stay.
    /// </summary>
    [Test]
    public void SkillsRequireNoLevel()
    {
        Assert.Multiple(() =>
        {
            Assert.That(this._gameConfiguration.Skills.Where(s => s.Requirements.Any(r => r.Attribute?.Designation == "Level")).Select(s => s.Name.ToString()), Is.Empty);
            Assert.That(this._gameConfiguration.Skills.Single(s => s.Number == 5).Requirements.Any(r => (r.Attribute?.Designation ?? string.Empty).Contains("Energy")), Is.True, "Flame still requires energy.");
        });
    }

    /// <summary>
    /// Tests that the NPCs and spots of the MonsterSetBase files are imported, e.g. of Lorencia.
    /// </summary>
    [Test]
    public void NpcsAndSpotsAreImported()
    {
        var lorencia = this._gameConfiguration.Maps.Single(m => m.Number == 0);
        var pasi = lorencia.MonsterSpawns.Single(s => s.MonsterDefinition?.Number == 254);
        var spiders = lorencia.MonsterSpawns.First(s => s.MonsterDefinition?.Number == 3);
        Assert.Multiple(() =>
        {
            Assert.That((pasi.X1, pasi.Y1, pasi.Direction), Is.EqualTo(((byte)118, (byte)113, Direction.SouthEast)));
            Assert.That((spiders.X1, spiders.Y1, spiders.X2, spiders.Y2, spiders.Quantity), Is.EqualTo(((byte)176, (byte)120, (byte)184, (byte)128, (short)10)));
            Assert.That(lorencia.MonsterSpawns.Where(s => s.MonsterDefinition?.Number == 250).Select(s => s.SpawnTrigger), Is.All.EqualTo(SpawnTrigger.Automatic), "Harold sits in the bar, where the file puts him.");
            Assert.That(this._gameConfiguration.Maps.Where(m => m.IsActive).SelectMany(m => m.MonsterSpawns).Where(s => s.MonsterDefinition?.IsActive == false).Select(s => s.MonsterDefinition!.Designation), Is.Empty);
        });
    }

    /// <summary>
    /// Tests that the item bank is active.
    /// </summary>
    [Test]
    public void JewelBankIsActive()
    {
        var plugIn = this._gameConfiguration.PlugInConfigurations.Single(c => c.TypeId == typeof(GameLogic.JewelBank.JewelBankFeaturePlugIn).GUID);
        Assert.That(plugIn.IsActive, Is.True);
    }

    /// <summary>
    /// Tests that the items of the shop files are sold by the NPCs, e.g. the Kris +9 with luck of Hanzo.
    /// </summary>
    [Test]
    public void ShopsAreImported()
    {
        var hanzo = this._gameConfiguration.Monsters.Single(m => m.Number == 251);
        var kris = hanzo.MerchantStore!.Items.Single(i => i.Definition?.Group == 0 && i.Definition.Number == 0);
        Assert.Multiple(() =>
        {
            Assert.That(kris.ItemSlot, Is.EqualTo(0));
            Assert.That(kris.Level, Is.EqualTo(9));
            Assert.That(kris.ItemOptions.Any(o => o.ItemOption?.OptionType == DataModel.Configuration.Items.ItemOptionTypes.Luck), Is.True);
            Assert.That(hanzo.MerchantStore.Items.Select(i => i.Definition!.IsActive), Is.All.True);
        });
    }

    /// <summary>
    /// Tests that the potions stack up to 255 pieces, and that the NPCs sell them in stacks of 255.
    /// </summary>
    [Test]
    public void PotionsStackTo255()
    {
        var largeHealingPotion = this._gameConfiguration.Items.Single(i => i.Group == 14 && i.Number == 3);
        var soldPotions = this._gameConfiguration.Monsters
            .Where(m => m.MerchantStore is not null)
            .SelectMany(m => m.MerchantStore!.Items)
            .Where(i => i.Definition == largeHealingPotion)
            .ToList();
        Assert.Multiple(() =>
        {
            Assert.That(largeHealingPotion.Durability, Is.EqualTo(255));
            Assert.That(soldPotions, Is.Not.Empty);
            Assert.That(soldPotions.Select(i => i.Durability), Is.All.EqualTo(255));
        });
    }

    /// <summary>
    /// Tests that the monster drops of the imported files replace the jewel drops of the initialization.
    /// </summary>
    [Test]
    public void MonsterDropsAreImported()
    {
        var lorencia = this._gameConfiguration.Maps.Single(m => m.Number == 0);
        var bless = this._gameConfiguration.Items.Single(i => i.Group == 14 && i.Number == 13);
        var symbol = this._gameConfiguration.Items.Single(i => i.Group == 14 && i.Number == 29);
        Assert.Multiple(() =>
        {
            Assert.That(lorencia.DropItemGroups.Any(g => g.ItemType == DataModel.Configuration.SpecialItemType.Jewel), Is.False);
            Assert.That(lorencia.DropItemGroups.Where(g => g.PossibleItems.Contains(bless)).Select(g => g.Chance), Is.EqualTo(new[] { 0.0001 }));
            Assert.That(lorencia.DropItemGroups.Count(g => g.PossibleItems.Contains(symbol)), Is.EqualTo(7));
            Assert.That(lorencia.DropItemGroups.Where(g => g.PossibleItems.Contains(symbol)).Select(g => g.Chance), Is.All.EqualTo(0.005));
        });
    }

    /// <summary>
    /// Tests that the items of the box of kundun +1 are imported: excellent items, e.g. a kris.
    /// </summary>
    [Test]
    public void BoxOfKundunItemsAreImported()
    {
        var box = this._gameConfiguration.Items.Single(i => i.Group == 14 && i.Number == 11);
        var kundunGroups = box.DropItems.Where(g => g.SourceItemLevel == 8).ToList();
        var kris = kundunGroups.Where(g => g.PossibleItems.Any(i => i.Group == 0 && i.Number == 0)).ToList();
        Assert.Multiple(() =>
        {
            Assert.That(kris.Select(g => g.ItemType).Distinct(), Is.EqualTo(new[] { DataModel.Configuration.SpecialItemType.Excellent }));

            // 60% one option, 39% two options and 1% three options, each exactly.
            Assert.That(kris.Select(g => g.ExcellentOptionsMaximumOptionsPerItem).Order(), Is.EqualTo(new int?[] { 1, 2, 3 }));
            Assert.That(kris.Select(g => g.ExcellentOptionsAddChance).Distinct(), Is.EqualTo(new float?[] { 1.0f }));
            var total = kris.Sum(g => g.Chance);
            Assert.That(kris.Single(g => g.ExcellentOptionsMaximumOptionsPerItem == 2).Chance / total, Is.EqualTo(0.39).Within(0.0001));
            Assert.That(kundunGroups.Where(g => g.ItemType != DataModel.Configuration.SpecialItemType.Money).Sum(g => g.Chance), Is.EqualTo(1.0).Within(0.0001));
        });
    }

    /// <summary>
    /// Tests that the items of the box of kundun +5 are excellent, by the grade of their section: 89% one option,
    /// 10% two options and 1% three options.
    /// </summary>
    [Test]
    public void BoxOfKundun5ItemsAreExcellentByGrade()
    {
        var box = this._gameConfiguration.Items.Single(i => i.Group == 14 && i.Number == 11);
        var groups = box.DropItems.Where(g => g.SourceItemLevel == 12 && g.ItemType != DataModel.Configuration.SpecialItemType.Money).ToList();
        double ShareOf(int options) => groups.Where(g => g.ExcellentOptionsMaximumOptionsPerItem == options).Sum(g => g.Chance) / groups.Sum(g => g.Chance);
        Assert.Multiple(() =>
        {
            Assert.That(groups.Select(g => g.ItemType).Distinct(), Is.EqualTo(new[] { DataModel.Configuration.SpecialItemType.Excellent }));
            Assert.That(groups.Select(g => g.ExcellentOptionsAddChance).Distinct(), Is.EqualTo(new float?[] { 1.0f }));
            Assert.That(ShareOf(1), Is.EqualTo(0.89).Within(0.0001));
            Assert.That(ShareOf(2), Is.EqualTo(0.10).Within(0.0001));
            Assert.That(ShareOf(3), Is.EqualTo(0.01).Within(0.0001));
        });
    }

    /// <summary>
    /// Tests that the item rewards of blood castle, chaos castle and devil square are imported.
    /// </summary>
    [Test]
    public void MiniGameItemRewardsAreImported()
    {
        DataModel.Configuration.MiniGameDefinition Game(DataModel.Configuration.MiniGameType type, int level) =>
            this._gameConfiguration.MiniGameDefinitions.Single(m => m.Type == type && m.GameLevel == level);
        var bloodCastleReward = Game(DataModel.Configuration.MiniGameType.BloodCastle, 1).Rewards
            .Single(r => r.RewardType is DataModel.Configuration.MiniGameRewardType.Item or DataModel.Configuration.MiniGameRewardType.ItemDrop);
        var bloodCastleGroup = bloodCastleReward.ItemReward!;
        Assert.Multiple(() =>
        {
            Assert.That(bloodCastleReward.RewardAmount, Is.EqualTo(2));
            Assert.That(bloodCastleGroup.PossibleItems.Single().Number, Is.EqualTo(11));
            Assert.That(bloodCastleGroup.ItemLevel, Is.EqualTo(8));
            Assert.That(Game(DataModel.Configuration.MiniGameType.ChaosCastle, 1).Rewards.Any(r => r.ItemReward is not null), Is.True);
            Assert.That(Game(DataModel.Configuration.MiniGameType.DevilSquare, 1).Rewards.Where(r => r.ItemReward is not null).Select(r => r.Rank), Is.All.EqualTo(1));
        });
    }

    /// <summary>
    /// Tests that every warp of the move list to a map with monsters has monsters around it, e.g. the third area of
    /// Kanturu, which the imported spots leave empty, and that the gemstone drops in Kanturu.
    /// </summary>
    [Test]
    public void KanturuWarpsHaveMonstersAndGemstones()
    {
        var gemstone = this._gameConfiguration.Items.Single(i => i.Group == 14 && i.Number == 41);
        var kanturuRuins = this._gameConfiguration.Maps.Single(m => m.Number == 37);
        var warpsWithoutMonsters = this._gameConfiguration.WarpList
            .Where(w => w.Gate?.Map == kanturuRuins)
            .Where(w => !kanturuRuins.MonsterSpawns.Any(s => s.MonsterDefinition?.ObjectKind == DataModel.Configuration.NpcObjectKind.Monster
                && System.Math.Abs(((s.X1 + s.X2) / 2) - ((w.Gate!.X1 + w.Gate.X2) / 2)) < 40
                && System.Math.Abs(((s.Y1 + s.Y2) / 2) - ((w.Gate.Y1 + w.Gate.Y2) / 2)) < 40))
            .Select(w => w.Name.ToString());
        Assert.Multiple(() =>
        {
            Assert.That(warpsWithoutMonsters, Is.Empty);
            Assert.That(kanturuRuins.DropItemGroups.Any(g => g.PossibleItems.Contains(gemstone)), Is.True);
        });
    }

    /// <summary>
    /// Tests that the cross shield is inactive and not sold.
    /// </summary>
    [Test]
    public void CrossShieldIsInactive()
    {
        var crossShield = this._gameConfiguration.Items.Single(i => i.Group == 6 && i.Number == 21);
        Assert.Multiple(() =>
        {
            Assert.That(crossShield.IsActive, Is.False);
            Assert.That(this._gameConfiguration.Monsters.Where(m => m.MerchantStore is not null).SelectMany(m => m.MerchantStore!.Items).Any(i => i.Definition == crossShield), Is.False);
        });
    }

    /// <summary>
    /// Tests the configuration of package 1: the rates, the experience by resets, the reset points, the start items and
    /// the schedules of the events.
    /// </summary>
    [Test]
    public void Package1IsConfigured()
    {
        var plugIns = this._gameConfiguration.PlugInConfigurations;
        var reset = plugIns.Single(c => c.TypeId == typeof(GameLogic.Resets.ResetFeaturePlugIn).GUID).GetConfiguration<GameLogic.Resets.ResetConfiguration>(null)!;
        var startItems = plugIns.Single(c => c.TypeId == typeof(GameLogic.PlugIns.StartItems.StartItemsPlugIn).GUID);
        var bloodCastle = plugIns.Single(c => c.TypeId == typeof(GameLogic.PlugIns.PeriodicTasks.BloodCastleStartPlugIn).GUID);
        var progression = GameLogic.Resets.ResetProgressionCalculator.Calculate(59, 0, reset);
        var vipProgression = GameLogic.Resets.ResetProgressionCalculator.Calculate(59, 0, reset, true);
        Assert.Multiple(() =>
        {
            Assert.That(this._gameConfiguration.ExperienceRate, Is.EqualTo(600));
            Assert.That(this._gameConfiguration.DropItemGroups.Any(g => g.ItemType == DataModel.Configuration.SpecialItemType.RandomItem && g.Chance == 0.5), Is.True);
            Assert.That(plugIns.Single(c => c.TypeId == typeof(GameLogic.Resets.ResetExperiencePlugIn).GUID).IsActive, Is.True);
            Assert.That(progression.TotalPointsAfterReset, Is.EqualTo(22_500), "50 x 400 + 10 x 250");
            Assert.That(vipProgression.TotalPointsAfterReset, Is.EqualTo(28_500), "50 x 500 + 10 x 350");
            Assert.That(reset.KeepCommand, Is.True);
            Assert.That(startItems.IsActive, Is.True);
            Assert.That(startItems.GetConfiguration<GameLogic.PlugIns.StartItems.StartItemsConfiguration>(null)!.Items, Has.Count.EqualTo(29));
            Assert.That(System.Text.Json.Nodes.JsonNode.Parse(bloodCastle.CustomConfiguration!)!["Timetable"]!["$values"]!.AsArray(), Has.Count.EqualTo(12));
        });
    }

    /// <summary>
    /// Tests that Crywolf, the Valley of Loren and the Barracks are in the move window.
    /// </summary>
    [Test]
    public void WarpListContainsCrywolfLorenAndBarracks()
    {
        Assert.Multiple(() =>
        {
            foreach (var (index, map) in new (int Index, int Map)[] { (26, 34), (24, 30), (35, 41) })
            {
                var warp = this._gameConfiguration.WarpList.FirstOrDefault(w => w.Index == index);
                Assert.That(warp?.IsWarpable, Is.True, $"Warp {index} is warpable.");
                Assert.That(warp?.Gate?.Map?.Number, Is.EqualTo(map), $"Warp {index} leads to map {map}.");
                Assert.That(warp?.Gate?.Map?.IsActive, Is.True, $"Map {map} is active.");
            }
        });
    }

    /// <summary>
    /// Tests the levels of the move window: the towns of the start from level 1, the Valley of Loren from 100 and Crywolf from 300.
    /// </summary>
    [Test]
    public void WarpLevelsOfTheMoveWindow()
    {
        int? Level(int index) => this._gameConfiguration.WarpList.FirstOrDefault(w => w.Index == index)?.LevelRequirement;

        Assert.That(Level(2), Is.EqualTo(1), "Lorencia");
        Assert.That(Level(3), Is.EqualTo(1), "Noria");
        Assert.That(Level(24), Is.EqualTo(100), "Valley of Loren");
        Assert.That(Level(26), Is.EqualTo(300), "Crywolf");
    }

    /// <summary>
    /// Tests that the custom jewels (group 14, numbers 180 to 187) exist and are prizes of the roulette.
    /// </summary>
    [Test]
    public void CustomJewelsExistAndArePrizesOfTheRoulette()
    {
        var jewels = this._gameConfiguration.Items.Where(i => i.Group == 14 && i.Number is >= 180 and <= 187).OrderBy(i => i.Number).ToList();
        Assert.That(jewels.Select(i => i.Name.ValueInNeutralLanguage), Is.EqualTo(new[] { "Jewel of Level", "Jewel of Skill", "Jewel of Luck", "Jewel of Additional", "Jewel of Excellent", "Jewel of Ancient", "Jewel of Full", "Jewel of Wing" }));

        var roulette = this._gameConfiguration.PlugInConfigurations.Single(c => c.TypeId == typeof(MUnique.OpenMU.GameLogic.Roulette.RouletteFeaturePlugIn).GUID)
            .GetConfiguration<MUnique.OpenMU.GameLogic.Roulette.RouletteConfiguration>(PlainConfigurationReferenceHandler.Instance);
        Assert.That(roulette!.Prizes.Where(p => p.ItemGroup == 14 && p.ItemNumber is >= 180 and <= 187).Select(p => p.ItemNumber), Is.EquivalentTo(Enumerable.Range(180, 8)));
    }

    /// <summary>
    /// Tests that the update adds the custom jewels to the prizes of a stored roulette configuration which lacks them,
    /// and keeps the other prizes.
    /// </summary>
    [Test]
    public void UpdateAddsCustomJewelsToStoredRoulettePrizes()
    {
        var plugInConfiguration = this._gameConfiguration.PlugInConfigurations.Single(c => c.TypeId == typeof(MUnique.OpenMU.GameLogic.Roulette.RouletteFeaturePlugIn).GUID);
        var configuration = plugInConfiguration.GetConfiguration<MUnique.OpenMU.GameLogic.Roulette.RouletteConfiguration>(PlainConfigurationReferenceHandler.Instance)!;
        var otherPrizes = configuration.Prizes.Count(p => p.ItemNumber is < 180 or > 187);
        configuration.Prizes = configuration.Prizes.Where(p => p.ItemNumber is < 180 or > 187).ToList();
        plugInConfiguration.SetConfiguration(configuration, PlainConfigurationReferenceHandler.Instance);

        AddSeason2CustomJewelsPlugIn.AddRoulettePrizes(this._gameConfiguration);
        AddSeason2CustomJewelsPlugIn.AddRoulettePrizes(this._gameConfiguration);

        var updated = plugInConfiguration.GetConfiguration<MUnique.OpenMU.GameLogic.Roulette.RouletteConfiguration>(PlainConfigurationReferenceHandler.Instance)!;
        Assert.That(updated.Prizes.Count(p => p.ItemNumber is >= 180 and <= 187), Is.EqualTo(8), "Each jewel once.");
        Assert.That(updated.Prizes.Count(p => p.ItemNumber is < 180 or > 187), Is.EqualTo(otherPrizes));
    }

    /// <summary>
    /// Tests that the wings of the second and third level and the capes have the wing options which the Jewel of Wing
    /// gives, and the wings of the first level don't.
    /// </summary>
    [Test]
    public void SecondAndThirdWingsAndCapesHaveWingOptions()
    {
        bool HasWingOptions((byte Group, short Number) wing) => this._gameConfiguration.Items.Single(i => i.Group == wing.Group && i.Number == wing.Number)
            .PossibleItemOptions.SelectMany(o => o.PossibleOptions).Any(o => o.OptionType == ItemOptionTypes.Wing);

        var firstWings = new (byte, short)[] { (12, 0), (12, 1), (12, 2) };
        var secondAndThirdWingsAndCapes = new (byte, short)[] { (12, 3), (12, 4), (12, 5), (12, 6), (13, 30), (12, 36), (12, 37), (12, 38), (12, 39), (12, 40) };
        Assert.That(firstWings.Where(HasWingOptions), Is.Empty, "First wings");

        // The jewels of additional and full find the recovery of health of wings by its attribute.
        Assert.That(
            new short[] { 3, 4, 5, 36, 37, 38, 39, 40 }.Where(n => !this._gameConfiguration.Items.Single(i => i.Group == 12 && i.Number == n)
                .PossibleItemOptions.SelectMany(o => o.PossibleOptions)
                .Any(o => o.OptionType == ItemOptionTypes.Option && o.PowerUpDefinition?.TargetAttribute == Stats.HealthRecoveryMultiplier)),
            Is.Empty,
            "Wings with the recovery of health");
        Assert.That(secondAndThirdWingsAndCapes.Where(w => !HasWingOptions(w)), Is.Empty, "Second and third wings, capes");
    }

    /// <summary>
    /// Tests that the chaos machine makes and takes no wings of the summoner and the rage fighter, which season 2
    /// doesn't have, but still makes the second and third wings of the other classes and the Cape of Lord.
    /// </summary>
    [Test]
    public void ChaosMachineMakesNoWingsOfClassesWhichSeason2DoesntHave()
    {
        var settings = this._gameConfiguration.Monsters.SelectMany(m => m.ItemCraftings).Select(c => c.SimpleCraftingSettings).OfType<DataModel.Configuration.ItemCrafting.SimpleCraftingSettings>().ToList();
        var results = settings.SelectMany(s => s.ResultItems).Select(r => r.ItemDefinition).OfType<ItemDefinition>().ToList();
        var ingredients = settings.SelectMany(s => s.RequiredItems).SelectMany(r => r.PossibleItems).ToList();
        var nonSeason2Wings = new short[] { 41, 42, 43, 49, 50 };

        Assert.That(results.Concat(ingredients).Where(i => i.Group == 12 && nonSeason2Wings.Contains(i.Number)), Is.Empty);
        Assert.That(results.Where(i => i.Group == 12).Select(i => (int)i.Number), Is.SupersetOf(new[] { 0, 1, 2, 3, 4, 5, 6, 36, 37, 38, 39, 40 }));
        Assert.That(results.Any(i => i.Group == 13 && i.Number == 30), Is.True, "Cape of Lord");
    }

    /// <summary>
    /// Tests the combat formulas of the MuAegis server: the skill multiplier up to 500%, the defense of the classes, the soul
    /// barrier up to 40% and the swell life as a multiplier of the maximum health up to 1.5.
    /// </summary>
    [Test]
    public void CombatFormulasAreThoseOfMuAegis()
    {
        float Operand(int classNumber, AttributeDefinition target, AttributeDefinition input) => this._gameConfiguration.CharacterClasses
            .Single(c => c.Number == classNumber).AttributeCombinations.First(r => r.TargetAttribute == target && r.InputAttribute == input).InputOperand;

        Assert.That(this._gameConfiguration.Attributes.Single(a => a == Stats.SkillMultiplier).MaximumValue, Is.EqualTo(5f));
        Assert.That(Operand(4, Stats.SkillMultiplier, Stats.TotalEnergy), Is.EqualTo(1f / 1500));
        Assert.That(Operand(0, Stats.DefenseBase, Stats.TotalAgility), Is.EqualTo(1f / 5));
        Assert.That(Operand(6, Stats.DefenseBase, Stats.TotalAgility), Is.EqualTo(1f / 5));
        Assert.That(Operand(8, Stats.DefenseBase, Stats.TotalAgility), Is.EqualTo(1f / 7));
        Assert.That(Operand(12, Stats.DefenseBase, Stats.TotalAgility), Is.EqualTo(1f / 4));
        Assert.That(Operand(16, Stats.DefenseBase, Stats.TotalAgility), Is.EqualTo(1f / 6));
        Assert.That(Operand(10, Stats.AttackSpeed, Stats.TotalAgility), Is.EqualTo(1f / 35));

        var soulBarrier = this._gameConfiguration.MagicEffects.Single(e => e.Number == 4).PowerUpDefinitions.Single(p => p.TargetAttribute == Stats.SoulBarrierReceiveDecrement);
        Assert.That(soulBarrier.Boost!.MaximumValue, Is.EqualTo(0.4f));
        var swellLife = this._gameConfiguration.MagicEffects.Single(e => e.Number == 130).PowerUpDefinitions.Single();
        Assert.That(swellLife.TargetAttribute, Is.EqualTo(Stats.MaximumHealth));
        Assert.That(swellLife.Boost!.MaximumValue, Is.EqualTo(1.5f));
    }

    /// <summary>
    /// Tests that the potions of the shield (SD) are out of the game: no drops, no mixes, not for sale, and not usable.
    /// </summary>
    [Test]
    public void ShieldPotionsAreOutOfTheGame()
    {
        static bool IsShieldPotion(ItemDefinition? item) => item is { Group: 14, Number: 35 or 36 or 37 or 38 or 39 or 40 or 133 };

        Assert.That(this._gameConfiguration.Items.Where(IsShieldPotion).Select(i => i.DropsFromMonsters), Is.All.False);
        Assert.That(this._gameConfiguration.Monsters.SelectMany(m => m.ItemCraftings).SelectMany(c => c.SimpleCraftingSettings?.ResultItems ?? []).Any(r => IsShieldPotion(r.ItemDefinition)), Is.False);
        Assert.That(this._gameConfiguration.DropItemGroups.SelectMany(g => g.PossibleItems).Any(IsShieldPotion), Is.False);
        Assert.That(this._gameConfiguration.CashShopConfiguration?.Packages.Where(p => p.Products.Any(product => IsShieldPotion(product.ItemDefinition))).Any(p => p.IsForSale) ?? false, Is.False);
        Assert.That(this._gameConfiguration.PlugInConfigurations.Single(c => c.TypeId == typeof(MUnique.OpenMU.GameLogic.PlayerActions.ItemConsumeActions.SmallShieldPotionConsumeHandlerPlugIn).GUID).IsActive, Is.False);
    }

    /// <summary>
    /// Tests that the talismans of the wings exist and the mixes of the wings of the first, second and third level take them.
    /// </summary>
    [Test]
    public void MixesOfTheWingsTakeTheTalismans()
    {
        var craftings = this._gameConfiguration.Monsters.Where(m => m.NpcWindow == NpcWindow.ChaosMachine).SelectMany(m => m.ItemCraftings).ToList();
        IEnumerable<short> TalismansOf(byte crafting) => craftings.Where(c => c.Number == crafting)
            .SelectMany(c => c.SimpleCraftingSettings!.RequiredItems).SelectMany(r => r.PossibleItems).Where(i => i.Group == 13 && i.Number >= 83).Select(i => i.Number); // Without the feather of the second wings (13/14).

        Assert.That(TalismansOf(11), Is.EquivalentTo(new short[] { 83, 84, 85 }));
        Assert.That(TalismansOf(7), Is.EquivalentTo(new short[] { 88, 89, 90, 92 }));
        Assert.That(TalismansOf(39), Is.EquivalentTo(new short[] { 200, 201, 202, 203, 87 }));
    }

    /// <summary>
    /// Tests that every talisman of the wings is a prize of the roulette, also after the update ran on a stored
    /// configuration without them, and that the update adds each one once.
    /// </summary>
    [Test]
    public void WingTalismansArePrizesOfTheRoulette()
    {
        var talismans = new short[] { 83, 84, 85, 87, 88, 89, 90, 92, 200, 201, 202, 203 };
        var plugInConfiguration = this._gameConfiguration.PlugInConfigurations.Single(c => c.TypeId == typeof(MUnique.OpenMU.GameLogic.Roulette.RouletteFeaturePlugIn).GUID);
        MUnique.OpenMU.GameLogic.Roulette.RouletteConfiguration Stored() => plugInConfiguration.GetConfiguration<MUnique.OpenMU.GameLogic.Roulette.RouletteConfiguration>(PlainConfigurationReferenceHandler.Instance)!;
        IEnumerable<short> TalismanPrizes() => Stored().Prizes.Where(p => p.ItemGroup == 13).Select(p => p.ItemNumber);
        Assert.That(TalismanPrizes(), Is.EquivalentTo(talismans), "Initialized");
        Assert.That(talismans, Is.SubsetOf(this._gameConfiguration.Items.Where(i => i.Group == 13).Select(i => i.Number)), "The prizes are items");

        var configuration = Stored();
        var otherPrizes = configuration.Prizes.Count(p => p.ItemGroup != 13);
        configuration.Prizes = configuration.Prizes.Where(p => p.ItemGroup != 13).ToList();
        plugInConfiguration.SetConfiguration(configuration, PlainConfigurationReferenceHandler.Instance);

        AddSeason2CustomJewelsPlugIn.AddRoulettePrizes(this._gameConfiguration, MUnique.OpenMU.GameLogic.Roulette.RouletteConfiguration.CreateWingTalismanPrizes());
        AddSeason2CustomJewelsPlugIn.AddRoulettePrizes(this._gameConfiguration, MUnique.OpenMU.GameLogic.Roulette.RouletteConfiguration.CreateWingTalismanPrizes());

        Assert.That(TalismanPrizes(), Is.EquivalentTo(talismans), "Updated, each talisman once");
        Assert.That(Stored().Prizes.Count(p => p.ItemGroup != 13), Is.EqualTo(otherPrizes));
    }

    /// <summary>
    /// Tests the ladder of rarity of the roulette: each jewel is more frequent alone than in its pack of 10, which is more
    /// frequent than of 20 and of 30, and every custom jewel and talisman of the wings is legendary and rarer than every
    /// jewel prize, all of them together below 1% of a spin.
    /// </summary>
    [Test]
    public void RouletteHasALadderOfRarity()
    {
        static bool IsLegendary(MUnique.OpenMU.GameLogic.Roulette.RoulettePrize p) => p.ItemGroup == 13 || (p.ItemGroup == 14 && p.ItemNumber is >= 180 and <= 187);
        var prizes = this.StoredRoulette().Prizes;
        var jewelPrizes = prizes.Where(p => !IsLegendary(p)).ToList();
        var legendary = prizes.Where(IsLegendary).ToList();

        Assert.That(legendary, Has.Count.EqualTo(20));
        Assert.That(legendary.Select(p => p.Rarity), Is.All.EqualTo(MUnique.OpenMU.GameLogic.Roulette.RouletteRarity.Legendary));
        Assert.That(legendary.Max(p => p.Weight), Is.LessThan(jewelPrizes.Min(p => p.Weight)), "Rarer than every jewel prize");
        Assert.That(legendary.Sum(p => p.Weight) / (double)prizes.Sum(p => p.Weight), Is.LessThan(0.01));

        (byte Group, short Number, short Pack)[] jewels = [(12, 15, 141), (14, 13, 30), (14, 14, 31), (14, 16, 136), (14, 22, 137), (14, 31, 138), (14, 41, 139), (14, 42, 140), (14, 44, 143)];
        Assert.That(jewelPrizes, Has.Count.EqualTo(jewels.Length * 4));
        foreach (var jewel in jewels)
        {
            var steps = new[]
            {
                jewelPrizes.Single(p => p.ItemGroup == jewel.Group && p.ItemNumber == jewel.Number && p.ItemLevel == 0),
                jewelPrizes.Single(p => p.ItemGroup == 12 && p.ItemNumber == jewel.Pack && p.ItemLevel == 0),
                jewelPrizes.Single(p => p.ItemGroup == 12 && p.ItemNumber == jewel.Pack && p.ItemLevel == 1),
                jewelPrizes.Single(p => p.ItemGroup == 12 && p.ItemNumber == jewel.Pack && p.ItemLevel == 2),
            };
            Assert.That(steps.Select(p => p.Weight), Is.Ordered.Descending.And.Unique, $"{jewel}");
            Assert.That(steps.Select(p => (int)p.Rarity), Is.EqualTo(new[] { 0, 1, 2, 3 }), $"{jewel}");
            Assert.That(this._gameConfiguration.Items.Single(i => i.Group == 12 && i.Number == jewel.Pack).MaximumItemLevel, Is.GreaterThanOrEqualTo(2), "The pack of 30");
        }
    }

    /// <summary>
    /// Tests that the update replaces the prizes of a stored roulette by the ladder of rarity, also a weight which was
    /// changed in the admin panel, and keeps the price of the roulette.
    /// </summary>
    [Test]
    public void UpdateReplacesTheStoredRoulettePrizes()
    {
        var plugInConfiguration = this._gameConfiguration.PlugInConfigurations.Single(c => c.TypeId == typeof(MUnique.OpenMU.GameLogic.Roulette.RouletteFeaturePlugIn).GUID);
        var configuration = this.StoredRoulette();
        var defaultCount = configuration.Prizes.Count;

        // The prizes of before: no packs, other weights, and a price changed in the admin panel.
        configuration.Prizes = configuration.Prizes.Where(p => p.ItemGroup != 12 || p.ItemNumber == 15).ToList();
        foreach (var prize in configuration.Prizes)
        {
            prize.Weight = 7;
        }

        configuration.Price = 3;
        plugInConfiguration.SetConfiguration(configuration, PlainConfigurationReferenceHandler.Instance);

        UpdateSeason2RouletteRaritiesPlugIn.UpdateRarities(this._gameConfiguration);

        var updated = this.StoredRoulette();
        int WeightOf(byte group, short number, byte level = 0) => updated.Prizes.Single(p => p.ItemGroup == group && p.ItemNumber == number && p.ItemLevel == level).Weight;
        Assert.That(updated.Prizes, Has.Count.EqualTo(defaultCount));
        Assert.That(WeightOf(12, 15), Is.EqualTo(2500), "Jewel of Chaos");
        Assert.That(WeightOf(14, 13), Is.EqualTo(2000), "Jewel of Bless");
        Assert.That(WeightOf(12, 30, 2), Is.EqualTo(120), "Pack of 30 Jewels of Bless");
        Assert.That(WeightOf(14, 186), Is.EqualTo(2), "Jewel of Full");
        Assert.That(WeightOf(13, 200), Is.EqualTo(2), "Talisman of Wing of Storm");
        Assert.That(updated.Price, Is.EqualTo(3), "The price stays");
    }

    /// <summary>
    /// Tests that Harold, who sells the items of the magic gladiator, sits in the bar of Lorencia all the time, as the
    /// MonsterSetBase file puts him, also after the update ran on a spawn which still wanders, and that the other
    /// wandering merchants keep wandering.
    /// </summary>
    [Test]
    public void HaroldStaysInTheBarOfLorencia()
    {
        var spawns = this._gameConfiguration.Maps.SelectMany(m => m.MonsterSpawns).ToList();
        var harold = spawns.Where(s => s.MonsterDefinition?.Number == 250 && s.GameMap?.Number == 0).ToList();
        Assert.That(harold.Any(s => s.X1 == 122 && s.Y1 == 126), "In the bar of Lorencia");
        Assert.That(harold.Select(s => s.SpawnTrigger), Is.All.EqualTo(SpawnTrigger.Automatic));
        Assert.That(spawns.Where(s => s.SpawnTrigger == SpawnTrigger.Wandering).Select(s => (int)s.MonsterDefinition!.Number), Does.Contain(248), "Martin wanders");

        harold[0].SpawnTrigger = SpawnTrigger.Wandering;
        UpdateSeason2FixedMerchantsPlugIn.FixMerchants(this._gameConfiguration);
        Assert.That(harold[0].SpawnTrigger, Is.EqualTo(SpawnTrigger.Automatic), "Updated");
    }

    /// <summary>
    /// Tests that the attack speed and the magic speed go up to 3300, so that agility up to 32767 keeps making
    /// characters faster (a Dark Wizard's magic speed is agility / 10).
    /// </summary>
    [Test]
    public void SpeedsGoUpTo3300()
    {
        float? Maximum(AttributeDefinition definition) => this._gameConfiguration.Attributes.Single(a => a == definition).MaximumValue;

        Assert.That(Maximum(Stats.AttackSpeed), Is.EqualTo(3300), "Attack speed");
        Assert.That(Maximum(Stats.MagicSpeed), Is.EqualTo(3300), "Magic speed");
    }

    /// <summary>
    /// Tests that the warp list contains only warps to active maps, e.g. no Elbeland.
    /// </summary>
    [Test]
    public void WarpListContainsOnlyActiveMaps()
    {
        Assert.Multiple(() =>
        {
            Assert.That(this._gameConfiguration.WarpList.Where(w => w.Gate?.Map?.IsActive == false).Select(w => w.Name.ToString()), Is.Empty);
            Assert.That(this._gameConfiguration.WarpList.Any(w => w.Gate?.Map?.Number == 0), Is.True, "Lorencia stays.");
        });
    }

    /// <summary>
    /// Tests that no portal (enter gate) of an active map leads into an inactive map of a later season, e.g. the portal
    /// of Atlans to Elbeland, and that the portals between the maps of Season 2 stay.
    /// </summary>
    [Test]
    public void NoPortalLeadsIntoAnInactiveMap()
    {
        var activeMaps = this._gameConfiguration.Maps.Where(m => m.IsActive).ToList();
        var gatesIntoInactiveMaps = activeMaps
            .SelectMany(m => m.EnterGates.Where(g => g.TargetGate?.Map?.IsActive != true).Select(g => $"{g.Number} of map {m.Number}"));
        var atlans = activeMaps.Single(m => m.Number == 7);
        Assert.Multiple(() =>
        {
            Assert.That(gatesIntoInactiveMaps, Is.Empty);
            Assert.That(atlans.EnterGates.Select(g => (int)g.Number), Does.Not.Contain(263), "Atlans to Elbeland");
            Assert.That(atlans.EnterGates.Select(g => (int)g.Number), Does.Contain(53), "Atlans to Tarkan stays");
            Assert.That(activeMaps.Single(m => m.Number == 0).EnterGates, Is.Not.Empty, "Lorencia keeps its portals");
        });
    }

    /// <summary>
    /// Tests that the update removes the portal of Atlans to Elbeland (gate 263) and a warp to Elbeland from an existing
    /// database, keeps the other portals and warps, and that it changes nothing when it's applied a second time.
    /// </summary>
    [Test]
    public async Task UpdateRemovesThePortalOfAtlansToElbelandAsync()
    {
        using var context = this._contextProvider.CreateNewContext(this._gameConfiguration);
        var atlans = this._gameConfiguration.Maps.Single(m => m.Number == 7);
        var elbeland = this._gameConfiguration.Maps.Single(m => m.Number == 51);
        var portal = context.CreateNew<EnterGate>();
        portal.Number = 263;
        portal.X1 = 13;
        portal.Y1 = 19;
        portal.X2 = 14;
        portal.Y2 = 20;
        portal.LevelRequirement = 10;
        portal.TargetGate = elbeland.ExitGates.First();
        atlans.EnterGates.Add(portal);
        var warp = context.CreateNew<WarpInfo>();
        warp.Index = 31;
        warp.Name = "Elbeland";
        warp.Gate = elbeland.ExitGates.First();
        this._gameConfiguration.WarpList.Add(warp);
        var gateCount = atlans.EnterGates.Count;
        var warpCount = this._gameConfiguration.WarpList.Count;

        await UpdateSeason2NoWaysIntoLaterMapsPlugIn.RemoveWaysIntoInactiveMapsAsync(context, this._gameConfiguration).ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(atlans.EnterGates.Select(g => (int)g.Number), Does.Not.Contain(263));
            Assert.That(atlans.EnterGates, Has.Count.EqualTo(gateCount - 1), "The other portals of Atlans stay");
            Assert.That(this._gameConfiguration.WarpList, Does.Not.Contain(warp));
            Assert.That(this._gameConfiguration.WarpList, Has.Count.EqualTo(warpCount - 1), "The other warps stay");
            Assert.That(this._gameConfiguration.Maps, Does.Contain(elbeland), "The map stays");
        });

        await UpdateSeason2NoWaysIntoLaterMapsPlugIn.RemoveWaysIntoInactiveMapsAsync(context, this._gameConfiguration).ConfigureAwait(false);
        Assert.That(atlans.EnterGates, Has.Count.EqualTo(gateCount - 1), "A second time changes nothing");
        Assert.That(this._gameConfiguration.WarpList, Has.Count.EqualTo(warpCount - 1), "A second time changes nothing");
    }

    /// <summary>
    /// Tests that the lucky coin, the coin of the roulette, is active and drops from the monsters of the maps.
    /// </summary>
    [Test]
    public void LuckyCoinDrops()
    {
        var coin = this._gameConfiguration.Items.Single(i => i.Group == 14 && i.Number == 100);
        var lorencia = this._gameConfiguration.Maps.Single(m => m.Number == 0);
        Assert.Multiple(() =>
        {
            Assert.That(coin.IsActive, Is.True);
            Assert.That(lorencia.DropItemGroups.Where(g => g.PossibleItems.Contains(coin)).Select(g => g.Chance), Is.EqualTo(new[] { 0.0005 }));
            Assert.That(lorencia.DropItemGroups.Where(g => g.PossibleItems.Contains(coin)).Select(g => g.MinimumMonsterLevel), Is.EqualTo(new byte?[] { 72 }));
        });
    }

    /// <summary>
    /// Tests that the automatic reset reduces the experience by 25 %.
    /// </summary>
    [Test]
    public void AutoResetReducesExperience()
    {
        var darkWizard = this._gameConfiguration.CharacterClasses.First(c => c.Number == 0);
        Assert.Multiple(() =>
        {
            Assert.That(darkWizard.StatAttributes.Any(s => s.Attribute?.Id == GameLogic.Attributes.Stats.AutoResetActive.Id), Is.True);
            Assert.That(
                darkWizard.AttributeCombinations.Any(r => r.TargetAttribute?.Id == GameLogic.Attributes.Stats.BonusExperienceRate.Id
                                                          && r.InputAttribute?.Id == GameLogic.Attributes.Stats.AutoResetActive.Id
                                                          && Math.Abs(r.InputOperand + 0.25f) < 0.001f),
                Is.True);
        });
    }

    /// <summary>
    /// Tests that the base stats are limited to 32767.
    /// </summary>
    [Test]
    public void BaseStatsAreLimited()
    {
        var strength = this._gameConfiguration.Attributes.Single(a => a.Id == GameLogic.Attributes.Stats.BaseStrength.Id);
        Assert.That(strength.MaximumValue, Is.EqualTo(32767));
    }

    /// <summary>
    /// Tests that the clients of Season 2 and Season 6 are supported, each with its own connect server,
    /// the one of Season 6 on the usual port 44405.
    /// </summary>
    [Test]
    public async Task ClientsOfSeason2AndSeason6AreSupportedAsync()
    {
        using var context = this._contextProvider.CreateNewContext();
        var clients = (await context.GetAsync<GameClientDefinition>().ConfigureAwait(false)).ToList();
        Assert.That(clients.Select(c => (c.Season, c.Episode)), Is.EquivalentTo(new (byte, byte)[] { (2, 0), (6, 3), (106, 3) }));

        var connectServers = (await context.GetAsync<ConnectServerDefinition>().ConfigureAwait(false)).ToList();
        Assert.That(connectServers, Has.Count.EqualTo(clients.Count));
        Assert.That(connectServers.Single(c => c.ClientListenerPort == 44405).Client!.Season, Is.EqualTo(6));
        Assert.That(connectServers.Single(c => c.ClientListenerPort == 44406).Client!.Season, Is.EqualTo(2));
        Assert.That(connectServers.Single(c => c.ClientListenerPort == 44407).Client!.Season, Is.EqualTo(106));
    }

    /// <summary>
    /// Tests that the key of the season 2 data is kept, although season 2 has no updates of its own: the update
    /// service reads it at each start of an existing database.
    /// </summary>
    [Test]
    public async Task InitializationKeyIsKeptAsync()
    {
        using var context = this._contextProvider.CreateNewContext();
        var states = (await context.GetAsync<ConfigurationUpdateState>().ConfigureAwait(false)).ToList();

        Assert.That(states.Select(state => state.InitializationKey), Is.EqualTo(new[] { VersionSeason2.DataInitialization.Id }));
        Assert.That(await DataUpdateService.DetermineInitializationKeyAsync(context).ConfigureAwait(false), Is.EqualTo(VersionSeason2.DataInitialization.Id));
    }

    /// <summary>
    /// Tests that the maximum level is 400, like in the original Season 2.
    /// </summary>
    [Test]
    public void MaximumLevelIs400()
    {
        Assert.That(this._gameConfiguration.MaximumLevel, Is.EqualTo(400));
    }

    /// <summary>
    /// Tests that the connect server of the season 2 client ignores unknown packets, and the others don't.
    /// </summary>
    [Test]
    public async Task ConnectServerOfSeason2IgnoresUnknownPacketsAsync()
    {
        using var context = this._contextProvider.CreateNewContext();
        var connectServers = (await context.GetAsync<ConnectServerDefinition>().ConfigureAwait(false)).ToList();
        Assert.That(connectServers.Single(c => c.Client!.Season == 2).DisconnectOnUnknownPacket, Is.False);
        Assert.That(connectServers.Where(c => c.Client!.Season != 2).Select(c => c.DisconnectOnUnknownPacket), Is.All.True);
    }

    /// <summary>
    /// Tests that the chat commands which add stat points are active.
    /// </summary>
    [Test]
    public void AddStatChatCommandsAreActive()
    {
        var plugIn = this._gameConfiguration.PlugInConfigurations.Single(c => c.TypeId == typeof(MUnique.OpenMU.GameLogic.PlugIns.ChatCommands.AddStrengthStatChatCommandPlugIn).GUID);
        Assert.That(plugIn.IsActive, Is.True);
    }

    /// <summary>
    /// Tests that the features of later seasons are inactive, and the MU helper and the cash shop (with the catalog of
    /// Season 2) are active.
    /// </summary>
    [Test]
    public void FeaturesOfLaterSeasonsAreInactive()
    {
        bool IsActive(Type type) => this._gameConfiguration.PlugInConfigurations.Single(c => c.TypeId == type.GUID).IsActive;
        Assert.Multiple(() =>
        {
            Assert.That(IsActive(typeof(MUnique.OpenMU.GameLogic.CashShop.CashShopFeaturePlugIn)), Is.True);
            Assert.That(IsActive(typeof(MUnique.OpenMU.GameLogic.Gens.GensFeaturePlugIn)), Is.False);
            Assert.That(IsActive(typeof(MUnique.OpenMU.GameLogic.MuHelper.MuHelperFeaturePlugIn)), Is.True);
            Assert.That(IsActive(typeof(MUnique.OpenMU.GameLogic.CashShop.VaultExtensionDeliveryPlugIn)), Is.False);
            Assert.That(IsActive(typeof(MUnique.OpenMU.GameLogic.CashShop.InventoryExtensionDeliveryPlugIn)), Is.False);
            Assert.That(IsActive(typeof(MUnique.OpenMU.GameLogic.VaultPages.VaultPagesFeaturePlugIn)), Is.True);
            Assert.That(this._gameConfiguration.MaximumMasterLevel, Is.EqualTo(0));
        });
    }

    /// <summary>
    /// Tests that the MU helper is free and available for all levels.
    /// </summary>
    [Test]
    public void MuHelperIsFreeForAllLevels()
    {
        var plugIn = this._gameConfiguration.PlugInConfigurations.Single(c => c.TypeId == typeof(MUnique.OpenMU.GameLogic.MuHelper.MuHelperFeaturePlugIn).GUID);
        var configuration = MUnique.OpenMU.PlugIns.PlugInConfigurationExtensions.GetConfiguration<MUnique.OpenMU.GameLogic.MuHelper.MuHelperConfiguration>(plugIn, null);
        Assert.That(configuration, Is.Not.Null);
        Assert.That(configuration!.CostPerStage, Is.Empty);
        Assert.That(configuration.MinLevel, Is.EqualTo(1));
        Assert.That(configuration.MaxLevel, Is.EqualTo(400));
    }

    /// <summary>
    /// Tests that the reset is active and requires level 350.
    /// </summary>
    [Test]
    public void ResetRequiresLevel350()
    {
        var plugIn = this._gameConfiguration.PlugInConfigurations.Single(c => c.TypeId == typeof(MUnique.OpenMU.GameLogic.Resets.ResetFeaturePlugIn).GUID);
        var configuration = MUnique.OpenMU.PlugIns.PlugInConfigurationExtensions.GetConfiguration<MUnique.OpenMU.GameLogic.Resets.ResetConfiguration>(plugIn, null);
        Assert.That(plugIn.IsActive, Is.True);
        Assert.That(configuration!.RequiredLevel, Is.EqualTo(350));
        Assert.That(configuration.LevelAfterReset, Is.EqualTo(1));
        Assert.That(configuration.LogOut, Is.False);
    }

    /// <summary>
    /// Tests that the VIP status of the account gives 30 % more experience and 20 % more item drops.
    /// </summary>
    [Test]
    public void VipGivesExperienceAndDropBonus()
    {
        var characterClass = this._gameConfiguration.CharacterClasses.First(c => c.Number == 0);
        using var context = this._contextProvider.CreateNewContext(this._gameConfiguration);
        var character = context.CreateNew<Character>();
        MUnique.OpenMU.GameLogic.CharacterInitialization.InitializeNewCharacter(context, character, characterClass);
        var account = context.CreateNew<Account>();
        var attributes = new MUnique.OpenMU.GameLogic.Attributes.ItemAwareAttributeSystem(account, character, this._gameConfiguration);

        Assert.That(attributes[MUnique.OpenMU.GameLogic.Attributes.Stats.BonusExperienceRate], Is.EqualTo(0).Within(0.001));

        attributes.AddElement(new MUnique.OpenMU.AttributeSystem.SimpleElement(1, MUnique.OpenMU.AttributeSystem.AggregateType.AddRaw), MUnique.OpenMU.GameLogic.Attributes.Stats.IsVip);

        Assert.Multiple(() =>
        {
            Assert.That(attributes[MUnique.OpenMU.GameLogic.Attributes.Stats.BonusExperienceRate], Is.EqualTo(0.3).Within(0.001));
            Assert.That(attributes[MUnique.OpenMU.GameLogic.Attributes.Stats.BonusItemDropRate], Is.EqualTo(0.2).Within(0.001));
        });
    }

    /// <summary>
    /// Tests that the cash shop is open and sells the catalog of the Season 2 script for WCoin (C): the VIP pass for
    /// 3, 7, 30 and 90 days, the lucky coins in packs of 1, 10 and 50, five seals for 1, 7 and 30 days and the boxes of
    /// Kundun +1 to +5, and that the categories and descriptions of the exported client script are set. The VIP pass
    /// for 30 days of the first catalog isn't for sale anymore, but its product stays for the cash shop storages.
    /// </summary>
    [Test]
    public void CashShopSellsTheSeason2Catalog()
    {
        var configuration = this._gameConfiguration.CashShopConfiguration!;
        var packages = configuration.Packages.OrderBy(p => p.PackageSequence).ToList();
        CashShopProduct Product(int priceSequence) => packages.SelectMany(p => p.Products).Single(p => p.PriceSequence == priceSequence);
        var cashShop = this._gameConfiguration.PlugInConfigurations.Single(c => c.TypeId == typeof(MUnique.OpenMU.GameLogic.CashShop.CashShopFeaturePlugIn).GUID);
        var settings = cashShop.GetConfiguration<MUnique.OpenMU.GameLogic.CashShop.CashShopSettings>(PlainConfigurationReferenceHandler.Instance)!;
        var forSale = Enumerable.Range(1, 13).Where(sequence => sequence != 2).ToList();
        Assert.Multiple(() =>
        {
            Assert.That((configuration.ScriptSaleZone, configuration.ScriptYear, configuration.ScriptYearId), Is.EqualTo(((short)512, (short)2026, (short)1)));
            Assert.That(packages.Select(p => p.PackageSequence), Is.EqualTo(Enumerable.Range(1, 13)));
            Assert.That(packages.Where(p => p.IsForSale).Select(p => p.PackageSequence), Is.EqualTo(forSale));
            Assert.That(packages, Has.All.Matches<CashShopPackage>(p => p.CoinType == CashShopCoinType.WCoinC && !p.IsBundle));
            Assert.That(packages.SelectMany(p => p.Products), Has.All.Matches<CashShopProduct>(p => MUnique.OpenMU.GameLogic.CashShop.CashShopProductDelivery.IsDeliverable(p)));
            Assert.That(packages[0].Products.Select(p => (p.ProductSequence, p.PriceSequence, p.Price, p.Duration.Days, p.Quantity)), Is.EquivalentTo(new[] { (1, 16, 150, 3, 1), (1, 1, 300, 7, 1), (1, 17, 1000, 30, 1), (1, 18, 2500, 90, 1) }), "VIP for 3, 7, 30 and 90 days");
            Assert.That((Product(1).ItemDefinition!.Group, Product(1).ItemDefinition!.Number), Is.EqualTo(((byte)14, (short)126)));
            Assert.That((Product(2).ProductSequence, MUnique.OpenMU.GameLogic.CashShop.VipDeliveryPlugIn.GetDays(Product(2))), Is.EqualTo((2, 30)), "The VIP pass for 30 days of the first catalog");
            Assert.That(new[] { 3, 4, 5 }.Select(s => Product(s).Quantity), Is.EqualTo(new[] { 1, 10, 50 }), "Lucky coins");
            Assert.That(Product(3).ItemDefinition!.Number, Is.EqualTo(100));
            Assert.That(packages.Skip(3).Take(5).Select(p => p.Products.Single(product => product.Duration == TimeSpan.FromDays(1)).PriceSequence), Is.EqualTo(new[] { 6, 7, 8, 9, 10 }), "The seals of the first catalog are the seals of 1 day.");
            Assert.That(packages.Skip(3).Take(5).Select(p => p.Products.First().ItemDefinition!.Number), Is.EqualTo(new short[] { 43, 44, 62, 63, 45 }), "Seals");
            foreach (var seal in packages.Skip(3).Take(5))
            {
                Assert.That(seal.Products.Select(p => (p.ProductSequence, p.Price, p.Duration.Days, p.Quantity)), Is.EquivalentTo(new[] { (seal.PackageSequence, 30, 1, 1), (seal.PackageSequence, 150, 7, 1), (seal.PackageSequence, 500, 30, 1) }), $"Seal package {seal.PackageSequence}");
            }

            Assert.That(packages.SelectMany(p => p.Products).Select(p => p.PriceSequence), Is.Unique);
            Assert.That(Enumerable.Range(11, 5).Select(s => (Product(s).ItemDefinition!.Number, Product(s).ItemLevel)), Is.EqualTo(Enumerable.Range(8, 5).Select(level => ((short)11, (byte)level))), "Boxes of Kundun");
            Assert.That(cashShop.IsActive, Is.True);
            Assert.That(this._gameConfiguration.PlugInConfigurations.Single(c => c.TypeId == typeof(MUnique.OpenMU.GameLogic.CashShop.VipDeliveryPlugIn).GUID).IsActive, Is.True);
            Assert.That(settings.ScriptLanguage, Is.EqualTo("pt-BR"));
            Assert.That(settings.ScriptCategories.Select(c => c.Name), Is.EqualTo(new[] { "VIP", "Roleta", "Selos", "Kundun" }));
            Assert.That(settings.ScriptCategories.SelectMany(c => c.PackageSequences), Is.EqualTo(forSale));
            Assert.That(settings.ScriptDescriptions.Single(d => d.PackageSequence == 1).Text, Does.StartWith("VIP na conta:#"));
            Assert.That(settings.ScriptDescriptions.Single(d => d.PackageSequence == 4).Text, Does.Contain("1, 7 ou 30 dias"));
        });
    }

    /// <summary>
    /// Tests that the update of the durations turns the first catalog of Season 2, with the VIP passes for 7 and 30 days
    /// in two packages and the seals of 30 minutes, into the catalog with the durations, keeps the other packages as they
    /// are, and changes nothing when it runs again.
    /// </summary>
    [Test]
    public void CashShopDurationsUpdateTurnsTheFirstCatalogIntoTheDurations()
    {
        using var context = this._contextProvider.CreateNewContext(this._gameConfiguration);
        var current = this._gameConfiguration.CashShopConfiguration;
        try
        {
            this._gameConfiguration.CashShopConfiguration = null;
            new VersionSeason2.CashShopInitializer(context, this._gameConfiguration).Initialize();
            var configuration = this._gameConfiguration.CashShopConfiguration!;
            RevertToTheFirstSeason2Catalog(configuration);
            configuration.Packages.Single(p => p.PackageSequence == 3).Products.Single(p => p.PriceSequence == 4).Price = 77;

            UpdateSeason2CashShopDurationsPlugIn.ApplyDurations(context, this._gameConfiguration);
            var afterFirstRun = configuration.Packages.SelectMany(p => p.Products).Select(p => (p.ProductSequence, p.PriceSequence, p.Price, p.Quantity, p.Duration)).OrderBy(p => p.PriceSequence).ToList();
            UpdateSeason2CashShopDurationsPlugIn.ApplyDurations(context, this._gameConfiguration);

            var products = configuration.Packages.SelectMany(p => p.Products).ToList();
            Assert.Multiple(() =>
            {
                Assert.That(configuration.Packages, Has.Count.EqualTo(13));
                Assert.That(products, Has.Count.EqualTo(4 + 1 + 3 + (5 * 3) + 5));
                Assert.That(products.Select(p => (p.ProductSequence, p.PriceSequence, p.Price, p.Quantity, p.Duration)).OrderBy(p => p.PriceSequence), Is.EqualTo(afterFirstRun), "A second run changes nothing.");
                Assert.That(configuration.Packages.Single(p => p.PackageSequence == 2).IsForSale, Is.False);
                Assert.That(products.Single(p => p.PriceSequence == 6).Duration, Is.EqualTo(TimeSpan.FromDays(1)), "The seal of 30 minutes is a seal of 1 day.");
                Assert.That(products.Single(p => p.PriceSequence == 6).Price, Is.EqualTo(30));
                Assert.That(products.Single(p => p.PriceSequence == 18).Duration, Is.EqualTo(TimeSpan.FromDays(90)));
                Assert.That(products.Single(p => p.PriceSequence == 4).Price, Is.EqualTo(77), "The lucky coins stay as they are.");
            });
        }
        finally
        {
            this._gameConfiguration.CashShopConfiguration = current;
        }
    }

    /// <summary>
    /// Tests that the update replaces the catalog of the Season 6 client, which a Season 2 database got from its
    /// initialization, by the catalog of Season 2, and that it keeps a catalog of the Season 2 script.
    /// </summary>
    [Test]
    public async Task CashShopUpdateReplacesTheCatalogOfTheSeason6ClientAsync()
    {
        using var context = this._contextProvider.CreateNewContext(this._gameConfiguration);
        var season2Catalog = this._gameConfiguration.CashShopConfiguration;
        this._gameConfiguration.CashShopConfiguration = null;
        new VersionSeasonSix.CashShopInitializer(context, this._gameConfiguration).Initialize();
        Assert.That(this._gameConfiguration.CashShopConfiguration!.ScriptYear, Is.EqualTo(2012));

        await AddSeason2CashShopPlugIn.AddCashShopAsync(context, this._gameConfiguration).ConfigureAwait(false);

        var updated = this._gameConfiguration.CashShopConfiguration!;
        Assert.That(updated.ScriptYear, Is.EqualTo(2026));
        Assert.That(updated.Packages, Has.Count.EqualTo(13));
        Assert.That(updated.Packages.SelectMany(p => p.Products).Count(), Is.EqualTo(28));

        await AddSeason2CashShopPlugIn.AddCashShopAsync(context, this._gameConfiguration).ConfigureAwait(false);
        Assert.That(this._gameConfiguration.CashShopConfiguration, Is.SameAs(updated), "A catalog of the Season 2 script stays.");
        Assert.That(season2Catalog, Is.Not.Null);
    }

    /// <summary>
    /// Tests that the pens of the Arena are leveling spots: each of them can be walked into from the walkway, through
    /// the gap in its fence, and isn't a safezone, and the spawn areas of their monsters cover the pen and are
    /// confined to it.
    /// </summary>
    [Test]
    public void ArenaPensAreEnterableAndConfined()
    {
        var arena = this._gameConfiguration.Maps.Single(m => m.Number == 6);
        var walkable = GetWalkableTiles(arena.TerrainData!, new(57, 83));
        Assert.Multiple(() =>
        {
            foreach (var tile in UpdateSeason2ArenaPensPlugIn.EntryTiles)
            {
                Assert.That(GetTerrainAttributes(arena.TerrainData!, tile), Is.Zero, $"The entry {tile} is walkable and no safezone.");
            }

            foreach (var spot in UpdateSeason2ArenaPensPlugIn.Spots)
            {
                Assert.That(walkable, Does.Contain((spot.CenterX, spot.CenterY)), $"The pen of monster {spot.MonsterNumber} can be entered.");
                Assert.That(GetTerrainAttributes(arena.TerrainData!, (spot.CenterX, spot.CenterY)) & (byte)TerrainAttributeType.Safezone, Is.Zero);

                // The monsters of later seasons, e.g. the Hero Mutant, aren't imported.
                var isActive = this._gameConfiguration.Monsters.Any(m => m.Number == spot.MonsterNumber && m.IsActive);
                var spawns = arena.MonsterSpawns.Where(spot.Matches).ToList();
                Assert.That(spawns, Has.Count.EqualTo(isActive ? 1 : 0), $"The spawn of monster {spot.MonsterNumber}");
                Assert.That(spawns.Select(spawn => spawn.IsConfinedToArea), Is.All.True, $"The spawn of monster {spot.MonsterNumber} is confined.");
                Assert.That(spawns.Select(spawn => (spawn.X1, spawn.Y1, spawn.X2, spawn.Y2)), Is.All.EqualTo((spot.X1, spot.Y1, spot.X2, spot.Y2)));
            }

            Assert.That(arena.MonsterSpawns.Count(s => s.IsConfinedToArea), Is.EqualTo(UpdateSeason2ArenaPensPlugIn.Spots.Count(spot => arena.MonsterSpawns.Any(spot.Matches))), "The other spots are not confined.");
            Assert.That(arena.MonsterSpawns.Count(s => s.IsConfinedToArea), Is.GreaterThanOrEqualTo(10));
        });
    }

    /// <summary>
    /// Tests that the update opens the entries of the pens of the Arena and confines their spots in an existing
    /// database, and that it changes nothing when it's applied a second time.
    /// </summary>
    [Test]
    public void UpdateOpensAndConfinesTheArenaPens()
    {
        var arena = this._gameConfiguration.Maps.Single(m => m.Number == 6);
        var oldTerrain = arena.TerrainData!.ToArray();
        foreach (var tile in UpdateSeason2ArenaPensPlugIn.EntryTiles)
        {
            oldTerrain[3 + (tile.Y * 256) + tile.X] = (byte)TerrainAttributeType.Blocked;
        }

        arena.TerrainData = oldTerrain;
        var spawnsOfSpots = UpdateSeason2ArenaPensPlugIn.Spots.SelectMany(spot => arena.MonsterSpawns.Where(spot.Matches).Select(spawn => (spot, spawn))).ToList();
        foreach (var (spot, spawn) in spawnsOfSpots)
        {
            (spawn.X1, spawn.Y1, spawn.X2, spawn.Y2) = ((byte)(spot.CenterX - 3), (byte)(spot.CenterY - 3), (byte)(spot.CenterX + 3), (byte)(spot.CenterY + 3));
            spawn.IsConfinedToArea = false;
        }

        Assert.That(GetWalkableTiles(oldTerrain, new(57, 83)), Does.Not.Contain(((byte)47, (byte)88)), "The pen of the Hero Mutants is closed before the update.");

        UpdateSeason2ArenaPensPlugIn.OpenPensAndConfineSpots(this._gameConfiguration);

        var fixedTerrain = arena.TerrainData;
        Assert.Multiple(() =>
        {
            Assert.That(fixedTerrain, Is.Not.SameAs(oldTerrain));
            Assert.That(UpdateSeason2ArenaPensPlugIn.EntryTiles.Select(tile => GetTerrainAttributes(fixedTerrain!, tile)), Is.All.Zero);
            Assert.That(Enumerable.Range(0, oldTerrain.Length).Count(i => oldTerrain[i] != fixedTerrain![i]), Is.EqualTo(UpdateSeason2ArenaPensPlugIn.EntryTiles.Count), "Other tiles stay.");
            Assert.That(spawnsOfSpots, Is.Not.Empty);
            foreach (var (spot, spawn) in spawnsOfSpots)
            {
                Assert.That(spawn.IsConfinedToArea, Is.True);
                Assert.That((spawn.X1, spawn.Y1, spawn.X2, spawn.Y2), Is.EqualTo((spot.X1, spot.Y1, spot.X2, spot.Y2)));
            }
        });

        UpdateSeason2ArenaPensPlugIn.OpenPensAndConfineSpots(this._gameConfiguration);
        Assert.That(arena.TerrainData, Is.SameAs(fixedTerrain), "A second time changes nothing");
        Assert.That(arena.MonsterSpawns.Count(s => s.IsConfinedToArea), Is.EqualTo(spawnsOfSpots.Count), "A second time changes nothing");
    }

    /// <summary>
    /// Tests that the Arena has no event or structure monsters, e.g. the Guardian Statues of the castle siege or the
    /// monsters of Chaos Castle, but keeps its leveling monsters of other maps and its NPCs, and that the Guardian
    /// Statue only spawns in the Valley of Loren, the map of the castle siege.
    /// </summary>
    [Test]
    public void ArenaHasNoEventMonsters()
    {
        var arena = this._gameConfiguration.Maps.Single(m => m.Number == 6);
        var monsterNumbers = arena.MonsterSpawns.Select(s => (int)s.MonsterDefinition!.Number).ToList();
        Assert.Multiple(() =>
        {
            Assert.That(arena.MonsterSpawns.Where(s => UpdateSeason2NoEventMonstersInArenaPlugIn.IsEventMonster(s.MonsterDefinition!)).Select(s => s.MonsterDefinition!.Designation), Is.Empty);
            Assert.That(arena.MonsterSpawns.Select(s => s.MonsterDefinition!.ObjectKind), Is.All.AnyOf(NpcObjectKind.Monster, NpcObjectKind.PassiveNpc));
            Assert.That(monsterNumbers, Does.Not.Contain(283), "Guardian Statue");
            Assert.That(monsterNumbers, Does.Not.Contain(173), "Chaos Castle 12");
            Assert.That(monsterNumbers.Count(n => n == 64), Is.EqualTo(3), "The Orc Archers stay.");
            Assert.That(monsterNumbers, Does.Contain(268), "The Death Angels of Kalima stay.");
            Assert.That(monsterNumbers, Does.Contain(255), "Lumen the Barmaid stays.");
            Assert.That(
                this._gameConfiguration.Maps.Where(m => m.Number != 30).SelectMany(m => m.MonsterSpawns).Where(s => s.MonsterDefinition?.Number == 283).Select(s => s.GameMap!.Name.ToString()),
                Is.Empty);
        });
    }

    /// <summary>
    /// Changes the catalog back to the first catalog of Season 2: the VIP passes for 7 and 30 days, whose quantity was
    /// the number of days, in two packages for sale, and the seals of 30 minutes for 50, 80, 60, 60 and 30 WCoin (C).
    /// </summary>
    private static void RevertToTheFirstSeason2Catalog(CashShopConfiguration configuration)
    {
        foreach (var package in configuration.Packages)
        {
            package.IsForSale = true;
            foreach (var product in package.Products.Where(p => p.PriceSequence > 15).ToList())
            {
                package.Products.Remove(product);
            }
        }

        var products = configuration.Packages.SelectMany(p => p.Products).ToList();
        foreach (var (priceSequence, days) in new[] { (1, 7), (2, 30) })
        {
            var vip = products.Single(p => p.PriceSequence == priceSequence);
            vip.Quantity = days;
            vip.Duration = TimeSpan.Zero;
        }

        foreach (var (priceSequence, price) in new[] { (6, 50), (7, 80), (8, 60), (9, 60), (10, 30) })
        {
            var seal = products.Single(p => p.PriceSequence == priceSequence);
            seal.Price = price;
            seal.Duration = TimeSpan.Zero;
        }
    }

    /// <summary>
    /// Tests that the update removes the Guardian Statues and the Chaos Castle monster from the Arena of an existing
    /// database, keeps the other spots, and that it changes nothing when it's applied a second time.
    /// </summary>
    [Test]
    public async Task UpdateRemovesEventMonstersFromTheArenaAsync()
    {
        using var context = this._contextProvider.CreateNewContext(this._gameConfiguration);
        var arena = this._gameConfiguration.Maps.Single(m => m.Number == 6);
        var otherSpawns = arena.MonsterSpawns.ToList();
        var eventSpawns = new[] { (283, 61, 50), (283, 61, 39), (283, 69, 45), (173, 67, 56) }.Select(spot =>
        {
            var spawn = context.CreateNew<MonsterSpawnArea>();
            spawn.GameMap = arena;
            spawn.MonsterDefinition = this._gameConfiguration.Monsters.Single(m => m.Number == spot.Item1);
            (spawn.X1, spawn.Y1, spawn.X2, spawn.Y2) = ((byte)spot.Item2, (byte)spot.Item3, (byte)spot.Item2, (byte)spot.Item3);
            spawn.Quantity = 1;
            spawn.SpawnTrigger = SpawnTrigger.Automatic;
            arena.MonsterSpawns.Add(spawn);
            return spawn;
        }).ToList();

        await UpdateSeason2NoEventMonstersInArenaPlugIn.RemoveEventMonstersFromArenaAsync(context, this._gameConfiguration).ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(arena.MonsterSpawns.Intersect(eventSpawns), Is.Empty);
            Assert.That(arena.MonsterSpawns, Is.EquivalentTo(otherSpawns), "The other spots stay");
        });

        await UpdateSeason2NoEventMonstersInArenaPlugIn.RemoveEventMonstersFromArenaAsync(context, this._gameConfiguration).ConfigureAwait(false);
        Assert.That(arena.MonsterSpawns, Is.EquivalentTo(otherSpawns), "A second time changes nothing");
    }

    /// <summary>
    /// The duels take place where the players are, and the arena is ready for the case that an admin activates its plug-in.
    /// </summary>
    [Test]
    public void DuelsAreInPlaceAndTheArenaIsReady()
    {
        var duels = this._gameConfiguration.DuelConfiguration!;
        Assert.Multiple(() =>
        {
            Assert.That(this._gameConfiguration.PlugInConfigurations.Single(c => c.TypeId == typeof(MUnique.OpenMU.GameLogic.PlugIns.DuelArenaFeaturePlugIn).GUID).IsActive, Is.False);
            Assert.That(duels.DuelAreas, Has.Count.EqualTo(4));
            Assert.That(duels.DuelAreas.All(a => a.FirstPlayerGate!.Map!.IsActive && a.SecondPlayerGate!.Map!.IsActive && a.SpectatorsGate!.Map!.IsActive), Is.True);
            Assert.That(duels.Exit, Is.Null, "The exit led to Vulcanus, which is inactive");
            Assert.That(duels.DuelAreas.First().FirstPlayerGate!.Map!.SafezoneMap?.Number, Is.EqualTo(0), "The players leave the arena to Lorencia");
            Assert.That(this._gameConfiguration.WarpList.Any(w => w.Gate?.Map?.Number == 64), Is.False, "Nobody warps into the arena");
        });
    }

    private static byte GetTerrainAttributes(byte[] terrainData, (byte X, byte Y) tile) => terrainData[3 + (tile.Y * 256) + tile.X];

    /// <summary>
    /// Gets the tiles which can be walked to from the start tile, with the safezones.
    /// </summary>
    private static HashSet<(byte X, byte Y)> GetWalkableTiles(byte[] terrainData, (byte X, byte Y) start)
    {
        var result = new HashSet<(byte X, byte Y)> { start };
        var queue = new Queue<(byte X, byte Y)>(result);
        while (queue.TryDequeue(out var tile))
        {
            foreach (var (dx, dy) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
            {
                var x = tile.X + dx;
                var y = tile.Y + dy;
                if (x is < 0 or > 255 || y is < 0 or > 255)
                {
                    continue;
                }

                var next = ((byte)x, (byte)y);
                if ((GetTerrainAttributes(terrainData, next) & ~(byte)TerrainAttributeType.Safezone) == 0 && result.Add(next))
                {
                    queue.Enqueue(next);
                }
            }
        }

        return result;
    }

    private static bool IsMasterTicketIngredientDrop(DropItemGroup group)
        => group.PossibleItems.Any(item => UpdateSeason2MasterEventsPlugIn.MasterTicketIngredients.Contains((item.Group, item.Number, group.ItemLevel ?? 0)));

    private static bool IsLevel380Item(ItemDefinition item)
    {
        return item.Requirements.Any(r => r.Attribute?.Designation == "Level" && r.MinimumValue >= 380);
    }

    private MUnique.OpenMU.GameLogic.Roulette.RouletteConfiguration StoredRoulette() =>
        this._gameConfiguration.PlugInConfigurations.Single(c => c.TypeId == typeof(MUnique.OpenMU.GameLogic.Roulette.RouletteFeaturePlugIn).GUID)
            .GetConfiguration<MUnique.OpenMU.GameLogic.Roulette.RouletteConfiguration>(PlainConfigurationReferenceHandler.Instance)!;
}
