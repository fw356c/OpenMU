// <copyright file="ChaosWeaponByItemLevelCraftingTest.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Tests;

using Microsoft.Extensions.Logging.Abstractions;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.DataModel.Configuration.Items;
using MUnique.OpenMU.DataModel.Entities;
using MUnique.OpenMU.GameLogic;
using MUnique.OpenMU.GameLogic.PlayerActions.Craftings;
using MUnique.OpenMU.Persistence;
using MUnique.OpenMU.Persistence.InMemory;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// Tests the <see cref="ChaosWeaponByItemLevelCrafting"/> with the configuration of season 2.
/// </summary>
[TestFixture]
public class ChaosWeaponByItemLevelCraftingTest
{
    private GameConfiguration _gameConfiguration = null!;
    private IGameContext _gameContext = null!;

    /// <summary>
    /// Creates the data of season 2.
    /// </summary>
    [OneTimeSetUp]
    public async ValueTask SetupAsync()
    {
        var contextProvider = new InMemoryPersistenceContextProvider();
        IDataInitializationPlugIn initialization = new Persistence.Initialization.VersionSeason2.DataInitialization(contextProvider, new NullLoggerFactory());
        await initialization.CreateInitialDataAsync(0, false).ConfigureAwait(false);
        this._gameConfiguration = (await contextProvider.CreateNewConfigurationContext().GetAsync<GameConfiguration>().ConfigureAwait(false)).First();

        var mapInitializer = new MapInitializer(this._gameConfiguration, new NullLogger<MapInitializer>(), NullDropGenerator.Instance, null);
        var gameContext = new GameContext(this._gameConfiguration, contextProvider, mapInitializer, new NullLoggerFactory(), new PlugInManager(null, new NullLoggerFactory(), null, null), NullDropGenerator.Instance, new ConfigurationChangeMediator());
        mapInitializer.PlugInManager = gameContext.PlugInManager;
        mapInitializer.PathFinderPool = gameContext.PathFinderPool;
        this._gameContext = gameContext;
    }

    /// <summary>
    /// Tests the success rate by the level and luck of the item and the jewels.
    /// </summary>
    /// <param name="level">The level of the item.</param>
    /// <param name="hasLuck">If set to <c>true</c>, the item has luck.</param>
    /// <param name="blessCount">The number of jewels of bless.</param>
    /// <param name="expectedRate">The expected success rate.</param>
    [TestCase(4, false, 0, 20)]
    [TestCase(9, false, 0, 60)]
    [TestCase(9, true, 2, 80)]
    [TestCase(13, true, 2, 100)]
    public async ValueTask SuccessRateAsync(byte level, bool hasLuck, int blessCount, byte expectedRate)
    {
        var chaosWeapon = this._gameConfiguration.Monsters.Where(m => m.NpcWindow == NpcWindow.ChaosMachine).SelectMany(m => m.ItemCraftings).First(c => c.Number == 1);
        Assert.That(chaosWeapon.ItemCraftingHandlerClassName, Is.EqualTo(typeof(ChaosWeaponByItemLevelCrafting).FullName));

        var player = await PlayerTestHelper.CreatePlayerAsync(this._gameContext).ConfigureAwait(false);
        var sword = player.PersistenceContext.CreateNew<Item>();
        sword.Definition = this._gameConfiguration.Items.First(i => i.Name.ValueInNeutralLanguage == "Short Sword");
        sword.Level = level;
        sword.Durability = 20;
        AddOption(player, sword, ItemOptionTypes.Option);
        if (hasLuck)
        {
            AddOption(player, sword, ItemOptionTypes.Luck);
        }

        await player.TemporaryStorage!.AddItemAsync(sword).ConfigureAwait(false);
        await this.AddJewelAsync(player, "Jewel of Chaos").ConfigureAwait(false);
        for (var i = 0; i < blessCount; i++)
        {
            await this.AddJewelAsync(player, "Jewel of Bless").ConfigureAwait(false);
        }

        var result = new ChaosWeaponByItemLevelCrafting(chaosWeapon.SimpleCraftingSettings!).TryGetRequiredItems(player, out _, out var successRate);

        Assert.That(result, Is.Null);
        Assert.That(successRate, Is.EqualTo(expectedRate));
    }

    private static void AddOption(Player player, Item item, ItemOptionType optionType)
    {
        var link = player.PersistenceContext.CreateNew<ItemOptionLink>();
        link.ItemOption = item.Definition!.PossibleItemOptions.SelectMany(o => o.PossibleOptions).First(o => o.OptionType == optionType);
        link.Level = 1;
        item.ItemOptions.Add(link);
    }

    private async ValueTask AddJewelAsync(Player player, string name)
    {
        var jewel = player.PersistenceContext.CreateNew<Item>();
        jewel.Definition = this._gameConfiguration.Items.First(i => i.Name.ValueInNeutralLanguage == name);
        jewel.Durability = 1;
        await player.TemporaryStorage!.AddItemAsync(jewel).ConfigureAwait(false);
    }
}
