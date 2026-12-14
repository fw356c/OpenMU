// <copyright file="GemstoneRefineryCraftingTest.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Tests;

using Microsoft.Extensions.Logging.Abstractions;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.DataModel.Configuration.Items;
using MUnique.OpenMU.DataModel.Entities;
using MUnique.OpenMU.GameLogic;
using MUnique.OpenMU.GameLogic.NPC;
using MUnique.OpenMU.GameLogic.PlayerActions.Items;
using MUnique.OpenMU.Persistence.Initialization.VersionSeasonSix;
using MUnique.OpenMU.Persistence.InMemory;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// Tests the refinery of gemstones of Elphis, which refines any number of gemstones at once.
/// </summary>
[TestFixture]
public class GemstoneRefineryCraftingTest
{
    private const byte GemstoneRefineryMixId = 33;

    private GameConfiguration _gameConfiguration = null!;

    private IGameContext _gameContext = null!;

    /// <summary>
    /// Sets up the game configuration.
    /// </summary>
    [OneTimeSetUp]
    public async ValueTask SetupAsync()
    {
        var contextProvider = new InMemoryPersistenceContextProvider();
        await new DataInitialization(contextProvider, new NullLoggerFactory()).CreateInitialDataAsync(0, false).ConfigureAwait(false);
        this._gameConfiguration = (await contextProvider.CreateNewConfigurationContext().GetAsync<GameConfiguration>().ConfigureAwait(false)).First();

        var mapInitializer = new MapInitializer(this._gameConfiguration, new NullLogger<MapInitializer>(), NullDropGenerator.Instance, null);
        var gameContext = new GameContext(this._gameConfiguration, contextProvider, mapInitializer, new NullLoggerFactory(), new PlugInManager(null, new NullLoggerFactory(), null, null), NullDropGenerator.Instance, new ConfigurationChangeMediator());
        mapInitializer.PlugInManager = gameContext.PlugInManager;
        mapInitializer.PathFinderPool = gameContext.PathFinderPool;
        this._gameContext = gameContext;
    }

    /// <summary>
    /// Tests that each gemstone is refined on its own: all gemstones are used, and each success gives a jewel of harmony.
    /// </summary>
    /// <param name="gemstoneCount">The number of gemstones.</param>
    [TestCase(1)]
    [TestCase(20)]
    [TestCase(32)]
    public async ValueTask RefinesEachGemstoneAsync(int gemstoneCount)
    {
        var player = await this.CreatePlayerAtElphisAsync().ConfigureAwait(false);
        for (var i = 0; i < gemstoneCount; i++)
        {
            await this.AddToRefineryAsync(player, 41).ConfigureAwait(false);
        }

        await new ItemCraftAction().MixItemsAsync(player, GemstoneRefineryMixId, 0).ConfigureAwait(false);

        var items = player.TemporaryStorage!.Items.ToList();
        Assert.Multiple(() =>
        {
            Assert.That(items.Any(item => item.Definition == this.GetItem(41)), Is.False, "All gemstones are used.");
            Assert.That(items.All(item => item.Definition == this.GetItem(42)), Is.True, "Only jewels of harmony are left.");
            Assert.That(items, Has.Count.LessThanOrEqualTo(gemstoneCount));
            if (gemstoneCount >= 20)
            {
                // At a success rate of 80%, less than half of them failing is practically impossible.
                Assert.That(items, Has.Count.GreaterThanOrEqualTo(gemstoneCount / 2));
            }
        });
    }

    private async ValueTask<Player> CreatePlayerAtElphisAsync()
    {
        var player = await PlayerTestHelper.CreatePlayerAsync(this._gameContext).ConfigureAwait(false);
        var elphis = this._gameConfiguration.Monsters.First(m => m.NpcWindow == NpcWindow.ElphisRefinery);
        player.OpenedNpc = new NonPlayerCharacter(null!, elphis, null!);
        return player;
    }

    private async ValueTask AddToRefineryAsync(Player player, short number)
    {
        var item = player.PersistenceContext.CreateNew<Item>();
        item.Definition = this.GetItem(number);
        item.Durability = 1;
        Assert.That(await player.TemporaryStorage!.AddItemAsync(item).ConfigureAwait(false), Is.True);
    }

    private ItemDefinition GetItem(short number) => this._gameConfiguration.Items.Single(item => item.Group == 14 && item.Number == number);
}
