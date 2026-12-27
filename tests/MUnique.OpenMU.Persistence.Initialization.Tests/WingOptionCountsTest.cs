// <copyright file="WingOptionCountsTest.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Tests;

using Microsoft.Extensions.Logging.Abstractions;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.DataModel.Configuration.ItemCrafting;
using MUnique.OpenMU.DataModel.Configuration.Items;
using MUnique.OpenMU.Persistence.Initialization.Updates;
using MUnique.OpenMU.Persistence.InMemory;

/// <summary>
/// Tests for the tables of the number of wing options which the chaos machine gives.
/// </summary>
[TestFixture]
internal class WingOptionCountsTest
{
    private const byte SecondWings = 7;
    private const byte Cape = 24;
    private const byte ThirdWings = 39;

    /// <summary>
    /// Tests that a new database has the tables, which give one option at most and offer all numbers of options.
    /// </summary>
    /// <param name="isSeason2">If set to <c>true</c>, the season 2 data is tested; otherwise, season 6.</param>
    [TestCase(true)]
    [TestCase(false)]
    public async Task NewDatabaseHasTablesAsync(bool isSeason2)
    {
        var (context, gameConfiguration) = await CreateConfigurationAsync(isSeason2).ConfigureAwait(false);
        using var _ = context;

        AssertTables(gameConfiguration);
    }

    /// <summary>
    /// Tests that the update adds the tables to an existing database with the same chances as before, and that applying
    /// it twice changes nothing.
    /// </summary>
    /// <param name="isSeason2">If set to <c>true</c>, the season 2 data is tested; otherwise, season 6.</param>
    [TestCase(true)]
    [TestCase(false)]
    public async Task UpdateAddsTablesAsync(bool isSeason2)
    {
        var (context, gameConfiguration) = await CreateConfigurationAsync(isSeason2).ConfigureAwait(false);
        using var _ = context;
        foreach (var number in new[] { SecondWings, Cape, ThirdWings })
        {
            var settings = GetSettings(gameConfiguration, number);
            gameConfiguration.WeightedValueTables.Remove(settings.ResultItemExcellentOptionCountTable!);
            settings.ResultItemExcellentOptionCountTable = null;
        }

        GetSettings(gameConfiguration, ThirdWings).ResultItemExcellentOptionChance = 0;
        GetThirdWingOptions(gameConfiguration).ForEach(option => option.Weight = 0);

        var update = CreateUpdate(isSeason2);
        await update.ApplyUpdateAsync(context, gameConfiguration).ConfigureAwait(false);
        var tableCount = gameConfiguration.WeightedValueTables.Count;
        await update.ApplyUpdateAsync(context, gameConfiguration).ConfigureAwait(false);

        AssertTables(gameConfiguration);
        Assert.That(gameConfiguration.WeightedValueTables, Has.Count.EqualTo(tableCount));
    }

    /// <summary>
    /// Tests that the update keeps the weights and chances which the server owner configured.
    /// </summary>
    [Test]
    public async Task UpdateKeepsConfiguredValuesAsync()
    {
        var (context, gameConfiguration) = await CreateConfigurationAsync(true).ConfigureAwait(false);
        using var _ = context;
        var settings = GetSettings(gameConfiguration, ThirdWings);
        settings.ResultItemExcellentOptionChance = 50;
        settings.ResultItemExcellentOptionCountTable!.Values.Single(v => v.Value == 4).Weight = 10;

        await CreateUpdate(true).ApplyUpdateAsync(context, gameConfiguration).ConfigureAwait(false);

        Assert.That(settings.ResultItemExcellentOptionChance, Is.EqualTo(50));
        Assert.That(settings.ResultItemExcellentOptionCountTable!.Values.Single(v => v.Value == 4).Weight, Is.EqualTo(10));
    }

    private static UpdatePlugInBase CreateUpdate(bool isSeason2)
        => isSeason2 ? new AddWingOptionCountsPlugInSeason2() : new AddWingOptionCountsPlugInSeason6();

    private static void AssertTables(GameConfiguration gameConfiguration)
    {
        Assert.Multiple(() =>
        {
            AssertTable(gameConfiguration, SecondWings, 20, 3);
            AssertTable(gameConfiguration, Cape, 20, 4);
            AssertTable(gameConfiguration, ThirdWings, 5, 4);
            Assert.That(
                GetThirdWingOptions(gameConfiguration).ToDictionary(o => o.Number, o => (int)o.Weight),
                Is.EquivalentTo(new Dictionary<int, int> { { 1, 4 }, { 2, 2 }, { 3, 7 }, { 4, 7 } }));
        });
    }

    private static void AssertTable(GameConfiguration gameConfiguration, byte craftingNumber, byte chance, int maximumOptions)
    {
        var settings = GetSettings(gameConfiguration, craftingNumber);
        var table = settings.ResultItemExcellentOptionCountTable;
        Assert.That(settings.ResultItemExcellentOptionChance, Is.EqualTo(chance), $"crafting {craftingNumber}");
        Assert.That(table, Is.Not.Null, $"crafting {craftingNumber}");
        Assert.That(gameConfiguration.WeightedValueTables, Does.Contain(table));
        Assert.That(table!.Values.Select(v => v.Value), Is.EquivalentTo(Enumerable.Range(1, maximumOptions)), $"crafting {craftingNumber}");
        Assert.That(table.Values.Where(v => v.Weight > 0).Select(v => v.Value), Is.EqualTo(new[] { 1 }), $"crafting {craftingNumber}");

        var offeredOptions = settings.ResultItems
            .Max(r => r.ItemDefinition!.PossibleItemOptions.SelectMany(o => o.PossibleOptions).Count(o => o.OptionType == ItemOptionTypes.Wing));
        Assert.That(maximumOptions, Is.EqualTo(offeredOptions), $"the table of crafting {craftingNumber} offers all options");
    }

    private static SimpleCraftingSettings GetSettings(GameConfiguration gameConfiguration, byte craftingNumber)
    {
        return gameConfiguration.Monsters
            .Where(m => m.NpcWindow == NpcWindow.ChaosMachine)
            .SelectMany(m => m.ItemCraftings)
            .Single(c => c.Number == craftingNumber)
            .SimpleCraftingSettings!;
    }

    private static List<IncreasableItemOption> GetThirdWingOptions(GameConfiguration gameConfiguration)
    {
        return GetSettings(gameConfiguration, ThirdWings).ResultItems.First().ItemDefinition!.PossibleItemOptions
            .SelectMany(o => o.PossibleOptions)
            .Where(o => o.OptionType == ItemOptionTypes.Wing)
            .ToList();
    }

    private static async Task<(IContext Context, GameConfiguration GameConfiguration)> CreateConfigurationAsync(bool isSeason2)
    {
        var contextProvider = new InMemoryPersistenceContextProvider();
        if (isSeason2)
        {
            await new VersionSeason2.DataInitialization(contextProvider, new NullLoggerFactory()).CreateInitialDataAsync(1, false).ConfigureAwait(false);
        }
        else
        {
            await new VersionSeasonSix.DataInitialization(contextProvider, new NullLoggerFactory()).CreateInitialDataAsync(1, false).ConfigureAwait(false);
        }

        var context = contextProvider.CreateNewConfigurationContext();
        return (context, (await context.GetAsync<GameConfiguration>().ConfigureAwait(false)).First());
    }
}
