// <copyright file="Season2BossDropTest.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Tests;

using Microsoft.Extensions.Logging.Abstractions;
using MUnique.OpenMU.DataModel;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.DataModel.Configuration.Items;
using MUnique.OpenMU.DataModel.Entities;
using MUnique.OpenMU.GameLogic;
using MUnique.OpenMU.GameLogic.Attributes;
using MUnique.OpenMU.Persistence;
using MUnique.OpenMU.Persistence.Initialization.Updates;
using MUnique.OpenMU.Persistence.InMemory;

/// <summary>
/// Tests the drops of the bosses of Season 2.
/// </summary>
[TestFixture]
internal class Season2BossDropTest
{
    private GameConfiguration _gameConfiguration = null!;

    /// <summary>
    /// Creates the initial data of Season 2 once for all tests.
    /// </summary>
    [OneTimeSetUp]
    public async Task SetUpAsync()
    {
        var contextProvider = new InMemoryPersistenceContextProvider();
        IDataInitializationPlugIn initialization = new Persistence.Initialization.VersionSeason2.DataInitialization(contextProvider, new NullLoggerFactory());
        await initialization.CreateInitialDataAsync(0, false).ConfigureAwait(false);
        this._gameConfiguration = (await contextProvider.CreateNewConfigurationContext().GetAsync<GameConfiguration>().ConfigureAwait(false)).First();
    }

    /// <summary>
    /// Tests what the bosses drop: the guaranteed items, and two drops by the configured chances, which are complete
    /// excellent items below level 380, talismans of the second and third wings, custom jewels but the Jewel of Full, or
    /// packs of ten jewels. The drops of the map, like Zen and common items, don't take their place.
    /// </summary>
    /// <param name="number">The number of the boss.</param>
    /// <param name="ancients">The number of guaranteed ancient items.</param>
    /// <param name="excellentLevels">The levels of the guaranteed excellent items of level 380.</param>
    [TestCase(275, 1, 2, 4)]
    [TestCase(295, 1, 2)]
    [TestCase(361, 1, 2)]
    [TestCase(349, 0, 2)]
    public async Task BossDropsRewardAsync(int number, int ancients, params int[] excellentLevels)
    {
        const int kills = 5000;
        var boss = this._gameConfiguration.Monsters.Single(m => m.Number == number);
        var chances = UpdateSeason2BossBalancePlugIn.ChancesOfBosses[(short)number];
        var generator = new DefaultDropGenerator(this._gameConfiguration, Rand.GetRandomizer());
        var player = await PlayerTestHelper.CreatePlayerAsync().ConfigureAwait(false);
        foreach (var group in this._gameConfiguration.Maps.Single(m => m.Number == 36).DropItemGroups)
        {
            player.CurrentMap!.Definition.DropItemGroups.Add(group);
        }

        int full = 0, third = 0, second = 0, custom = 0, tens = 0;
        for (var i = 0; i < kills; i++)
        {
            var (drops, money) = await generator.GenerateItemDropsAsync(boss, 1000, player).ConfigureAwait(false);
            var items = drops.ToList();
            Assert.That(money, Is.Null);
            Assert.That(items, Has.Count.EqualTo(ancients + excellentLevels.Length + 1 + 2));
            Assert.That(items.Take(ancients).All(item => item.ItemSetGroups.Any(s => s.AncientSetDiscriminator != 0)), Is.True);
            var guaranteed = items.Skip(ancients).Take(excellentLevels.Length).ToList();
            Assert.That(guaranteed.Select(item => (int)item.Level), Is.EquivalentTo(excellentLevels));
            Assert.That(guaranteed.All(item => UpdateSeason2BossStrengthPlugIn.Level380Items.Contains((item.Definition!.Group, item.Definition.Number))), Is.True);
            var coins = items[^3];
            Assert.That((coins.Definition!.Group, coins.Definition.Number, coins.Level, coins.Durability), Is.EqualTo((14, 100, 0, 20.0)), "20 lucky coins");
            foreach (var item in items.TakeLast(2))
            {
                var id = (item.Definition!.Group, item.Definition.Number);
                Assert.That(item.Level, Is.Zero);
                if (id.Group < 12)
                {
                    full++;
                    Assert.That(id.Group, Is.Not.EqualTo(6));
                    Assert.That(item.Definition.Requirements.Any(r => r.Attribute == Stats.Level && r.MinimumValue >= 380), Is.False);
                    Assert.That(item.ItemOptions.Count(o => o.ItemOption?.OptionType == ItemOptionTypes.Excellent), Is.EqualTo(6), item.Definition.Name.ToString());
                    Assert.That(item.ItemOptions.Count(o => o.ItemOption?.OptionType == ItemOptionTypes.Luck), Is.EqualTo(1), item.Definition.Name.ToString());
                    Assert.That(item.ItemOptions.Any(o => o.ItemOption?.OptionType == ItemOptionTypes.Option), Is.False);
                    Assert.That(item.HasSkill, Is.EqualTo(item.CanHaveSkill()));
                }
                else if (id.Group == 13)
                {
                    _ = id.Number is 87 or >= 200 and <= 203 ? third++ : second++;
                    Assert.That(id.Number, Is.AnyOf(87, 88, 89, 90, 92, 200, 201, 202, 203));
                }
                else if (id.Group == 14)
                {
                    custom++;
                    Assert.That(id.Number, Is.InRange(180, 187).And.Not.EqualTo(186));
                }
                else
                {
                    tens++;
                    Assert.That(UpdateSeason2BossStrengthPlugIn.PackedJewels, Does.Contain(id));
                }
            }
        }

        const double draws = kills * 2;
        await TestContext.Out.WriteLineAsync($"{boss.Designation}: full {full / draws:P1}, third {third / draws:P1}, second {second / draws:P1}, custom {custom / draws:P1}, 10 jewels {tens / draws:P1}; {boss.DropItemGroups.Single(g => g.ExcellentOptionsMaximumOptionsPerItem == 6).PossibleItems.Count} kinds of full items").ConfigureAwait(false);
        Assert.Multiple(() =>
        {
            Assert.That(full / draws * 100, Is.EqualTo(chances.FullItem).Within(1.2));
            Assert.That(third / draws * 100, Is.EqualTo(chances.ThirdWingTalisman).Within(1.2));
            Assert.That(second / draws * 100, Is.EqualTo(chances.SecondWingTalisman).Within(1.2));
            Assert.That(custom / draws * 100, Is.EqualTo(chances.CustomJewel).Within(1.2));
            Assert.That(tens / draws * 100, Is.EqualTo(chances.JewelPack).Within(2.5));
        });
    }
}
