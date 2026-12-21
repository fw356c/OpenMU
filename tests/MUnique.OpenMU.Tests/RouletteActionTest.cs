// <copyright file="RouletteActionTest.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Tests;

using MUnique.OpenMU.DataModel.Configuration.Items;
using MUnique.OpenMU.DataModel.Entities;
using MUnique.OpenMU.GameLogic;
using MUnique.OpenMU.GameLogic.Roulette;

/// <summary>
/// Tests the <see cref="RouletteAction"/>.
/// </summary>
[TestFixture]
public class RouletteActionTest
{
    /// <summary>
    /// Tests that the prize is drawn by the weights.
    /// </summary>
    [Test]
    public void DrawsPrizeByWeight()
    {
        var prizes = new List<RoulettePrize>
        {
            new() { ItemNumber = 1, Weight = 3 },
            new() { ItemNumber = 2, Weight = 0 },
            new() { ItemNumber = 3, Weight = 1 },
        };

        Assert.Multiple(() =>
        {
            Assert.That(RouletteAction.DrawPrizeIndex(prizes, 0), Is.EqualTo(0));
            Assert.That(RouletteAction.DrawPrizeIndex(prizes, 2), Is.EqualTo(0));
            Assert.That(RouletteAction.DrawPrizeIndex(prizes, 3), Is.EqualTo(2));
        });
    }

    /// <summary>
    /// Tests that a spin consumes one coin of the stack and gives the prize.
    /// </summary>
    [Test]
    public async ValueTask SpinConsumesOneCoinAndGivesPrizeAsync()
    {
        var player = await PlayerTestHelper.CreatePlayerAsync().ConfigureAwait(false);
        await player.PlayerState.TryAdvanceToAsync(PlayerState.EnteredWorld).ConfigureAwait(false);
        var coinDefinition = new ItemDefinition { Name = "Lucky Coin", Group = 14, Number = 100, Width = 1, Height = 1, Durability = 255 };
        var jewel = new ItemDefinition { Name = "Jewel of Bless", Group = 14, Number = 13, Width = 1, Height = 1, Durability = 1 };
        player.GameContext.Configuration.Items.Add(coinDefinition);
        player.GameContext.Configuration.Items.Add(jewel);
        player.GameContext.FeaturePlugIns.AddPlugIn(
            new RouletteFeaturePlugIn { Configuration = new RouletteConfiguration { Prizes = [new() { ItemGroup = 14, ItemNumber = 13, Weight = 1 }] } },
            true);
        var coin = player.PersistenceContext.CreateNew<Item>();
        coin.Definition = coinDefinition;
        coin.Durability = 3;
        Assert.That(await player.Inventory!.AddItemAsync(coin).ConfigureAwait(false), Is.True);

        var prize = await new RouletteAction().SpinAsync(player).ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(prize?.Definition, Is.SameAs(jewel));
            Assert.That(coin.Durability, Is.EqualTo(2));
            Assert.That(player.Inventory.Items, Contains.Item(prize));
        });
    }

    /// <summary>
    /// Tests that the roulette can't be spun without a coin.
    /// </summary>
    [Test]
    public async ValueTask NoSpinWithoutCoinAsync()
    {
        var player = await PlayerTestHelper.CreatePlayerAsync().ConfigureAwait(false);
        await player.PlayerState.TryAdvanceToAsync(PlayerState.EnteredWorld).ConfigureAwait(false);
        player.GameContext.FeaturePlugIns.AddPlugIn(new RouletteFeaturePlugIn { Configuration = new RouletteConfiguration() }, true);

        Assert.That(await new RouletteAction().SpinAsync(player).ConfigureAwait(false), Is.Null);
    }

    /// <summary>
    /// Tests that a spin which costs several coins takes them from more than one stack.
    /// </summary>
    [Test]
    public async ValueTask SpinTakesThePriceFromSeveralStacksAsync()
    {
        var player = await PlayerTestHelper.CreatePlayerAsync().ConfigureAwait(false);
        await player.PlayerState.TryAdvanceToAsync(PlayerState.EnteredWorld).ConfigureAwait(false);
        var coinDefinition = new ItemDefinition { Name = "Lucky Coin", Group = 14, Number = 100, Width = 1, Height = 1, Durability = 255 };
        var jewel = new ItemDefinition { Name = "Jewel of Bless", Group = 14, Number = 13, Width = 1, Height = 1, Durability = 1 };
        player.GameContext.Configuration.Items.Add(coinDefinition);
        player.GameContext.Configuration.Items.Add(jewel);
        var configuration = new RouletteConfiguration { Price = 5, Prizes = [new() { ItemGroup = 14, ItemNumber = 13, Weight = 1, Count = 3 }] };
        player.GameContext.FeaturePlugIns.AddPlugIn(new RouletteFeaturePlugIn { Configuration = configuration }, true);
        await AddCoinAsync(player, coinDefinition, 3).ConfigureAwait(false);
        await AddCoinAsync(player, coinDefinition, 4).ConfigureAwait(false);

        var prize = await new RouletteAction().SpinAsync(player).ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(prize, Is.Not.Null);
            Assert.That(RouletteAction.GetBalance(player, configuration), Is.EqualTo(2));
            Assert.That(player.Inventory!.Items.Count(i => i.Definition == jewel), Is.EqualTo(3));
        });
    }

    /// <summary>
    /// Tests that a spin can cost zen, and is refused without enough of it.
    /// </summary>
    [Test]
    public async ValueTask SpinCostsZenAsync()
    {
        var player = await PlayerTestHelper.CreatePlayerAsync().ConfigureAwait(false);
        await player.PlayerState.TryAdvanceToAsync(PlayerState.EnteredWorld).ConfigureAwait(false);
        var jewel = new ItemDefinition { Name = "Jewel of Bless", Group = 14, Number = 13, Width = 1, Height = 1, Durability = 1 };
        player.GameContext.Configuration.Items.Add(jewel);
        var configuration = new RouletteConfiguration { Currency = RouletteCurrency.Zen, Price = 1000, Prizes = [new() { ItemGroup = 14, ItemNumber = 13, Weight = 1 }] };
        player.GameContext.FeaturePlugIns.AddPlugIn(new RouletteFeaturePlugIn { Configuration = configuration }, true);
        player.Money = 1500;

        var first = await new RouletteAction().SpinAsync(player).ConfigureAwait(false);
        var second = await new RouletteAction().SpinAsync(player).ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(first, Is.Not.Null);
            Assert.That(second, Is.Null);
            Assert.That(player.Money, Is.EqualTo(500));
        });
    }

    /// <summary>
    /// Tests that ten spins at once take ten coins and give ten prizes.
    /// </summary>
    [Test]
    public async ValueTask TenSpinsTakeTenCoinsAndGiveTenPrizesAsync()
    {
        var (player, configuration, coinDefinition, prize) = await CreateRouletteAsync(1, 1).ConfigureAwait(false);
        await AddCoinAsync(player, coinDefinition, 12).ConfigureAwait(false);

        var won = await new RouletteAction().SpinManyAsync(player, 10).ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(won, Has.Count.EqualTo(10));
            Assert.That(RouletteAction.GetBalance(player, configuration), Is.EqualTo(2));
            Assert.That(player.Inventory!.Items.Count(i => i.Definition == prize), Is.EqualTo(10));
        });
    }

    /// <summary>
    /// Tests that ten spins at once spin none without the coins for all of them.
    /// </summary>
    [Test]
    public async ValueTask TenSpinsNeedTenCoinsAsync()
    {
        var (player, configuration, coinDefinition, prize) = await CreateRouletteAsync(1, 1).ConfigureAwait(false);
        await AddCoinAsync(player, coinDefinition, 9).ConfigureAwait(false);

        var won = await new RouletteAction().SpinManyAsync(player, 10).ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(won, Is.Empty);
            Assert.That(RouletteAction.GetBalance(player, configuration), Is.EqualTo(9));
            Assert.That(player.Inventory!.Items.Any(i => i.Definition == prize), Is.False);
        });
    }

    /// <summary>
    /// Tests that ten spins at once spin none and keep the coins when not all prizes fit into the inventory.
    /// </summary>
    [Test]
    public async ValueTask TenSpinsNeedSpaceForAllPrizesAsync()
    {
        // Ten prizes of 2x4 need 80 slots; the inventory has 64.
        var (player, configuration, coinDefinition, prize) = await CreateRouletteAsync(2, 4).ConfigureAwait(false);
        await AddCoinAsync(player, coinDefinition, 10).ConfigureAwait(false);

        var won = await new RouletteAction().SpinManyAsync(player, 10).ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(won, Is.Empty);
            Assert.That(RouletteAction.GetBalance(player, configuration), Is.EqualTo(10));
            Assert.That(player.Inventory!.Items.Any(i => i.Definition == prize), Is.False);
        });
    }

    /// <summary>
    /// Tests that more spins at once than the configured maximum are refused.
    /// </summary>
    [Test]
    public async ValueTask NoMoreSpinsAtOnceThanTheMaximumAsync()
    {
        var (player, configuration, coinDefinition, _) = await CreateRouletteAsync(1, 1).ConfigureAwait(false);
        await AddCoinAsync(player, coinDefinition, 20).ConfigureAwait(false);

        var won = await new RouletteAction().SpinManyAsync(player, configuration.MaximumSpinsAtOnce + 1).ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(won, Is.Empty);
            Assert.That(RouletteAction.GetBalance(player, configuration), Is.EqualTo(20));
        });
    }

    private static async ValueTask<(Player Player, RouletteConfiguration Configuration, ItemDefinition Coin, ItemDefinition Prize)> CreateRouletteAsync(byte prizeWidth, byte prizeHeight)
    {
        var player = await PlayerTestHelper.CreatePlayerAsync().ConfigureAwait(false);
        await player.PlayerState.TryAdvanceToAsync(PlayerState.EnteredWorld).ConfigureAwait(false);
        var coinDefinition = new ItemDefinition { Name = "Lucky Coin", Group = 14, Number = 100, Width = 1, Height = 1, Durability = 255 };
        var prize = new ItemDefinition { Name = "Prize", Group = 14, Number = 13, Width = prizeWidth, Height = prizeHeight, Durability = 1 };
        player.GameContext.Configuration.Items.Add(coinDefinition);
        player.GameContext.Configuration.Items.Add(prize);
        var configuration = new RouletteConfiguration { Prizes = [new() { ItemGroup = 14, ItemNumber = 13, Weight = 1 }] };
        player.GameContext.FeaturePlugIns.AddPlugIn(new RouletteFeaturePlugIn { Configuration = configuration }, true);
        return (player, configuration, coinDefinition, prize);
    }

    private static async ValueTask AddCoinAsync(Player player, ItemDefinition definition, byte amount)
    {
        var coin = player.PersistenceContext.CreateNew<Item>();
        coin.Definition = definition;
        coin.Durability = amount;
        Assert.That(await player.Inventory!.AddItemAsync(coin).ConfigureAwait(false), Is.True);
    }
}
