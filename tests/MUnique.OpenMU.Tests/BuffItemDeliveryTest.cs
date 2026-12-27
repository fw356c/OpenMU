// <copyright file="BuffItemDeliveryTest.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Tests;

using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.DataModel.Configuration.Items;
using MUnique.OpenMU.DataModel.Entities;
using MUnique.OpenMU.GameLogic;
using MUnique.OpenMU.GameLogic.Attributes;
using MUnique.OpenMU.GameLogic.CashShop;
using MUnique.OpenMU.GameLogic.PlayerActions.CashShop;
using MUnique.OpenMU.GameLogic.PlayerActions.ItemConsumeActions;
using MUnique.OpenMU.GameLogic.Views.CashShop;
using MUnique.OpenMU.Persistence;
using MUnique.OpenMU.Persistence.InMemory;
using BasicModel = MUnique.OpenMU.Persistence.BasicModel;

/// <summary>
/// Tests the buffs of buff items, e.g. seals: that using them from the cash shop storage applies the buff directly,
/// that consuming them in the inventory applies it, too, and that the character keeps them until they end.
/// </summary>
[TestFixture]
public class BuffItemDeliveryTest
{
    private const int SealPackage = 4;
    private const int SealProductSequence = 4;
    private const int OneDaySeal = 6;
    private const int SevenDaysSeal = 19;
    private const int ThirtyDaysSeal = 20;
    private const int HalfHourSeal = 29;
    private const int WealthSealPackage = 5;
    private const int WealthSeal = 7;
    private const int InventorySlot = 12;

    /// <summary>
    /// The sub type of the effects of the experience seals, which replace each other.
    /// </summary>
    private const byte ExperienceSealSubType = 24;

    private static readonly TimeSpan Tolerance = TimeSpan.FromMinutes(1);

    private readonly CashShopActions _actions = new();

    private GameConfiguration _gameConfiguration = null!;

    private ItemDefinition SealOfAscension => this._gameConfiguration.Items.Single(i => i.Group == 13 && i.Number == 43);

    private ItemDefinition SealOfWealth => this._gameConfiguration.Items.Single(i => i.Group == 13 && i.Number == 44);

    /// <summary>
    /// Creates the season 6 data, which has the seals, once for all tests.
    /// </summary>
    /// <returns>The task.</returns>
    [OneTimeSetUp]
    public async Task SetUpAsync()
    {
        var contextProvider = new InMemoryPersistenceContextProvider();
        var dataInitialization = new Persistence.Initialization.VersionSeasonSix.DataInitialization(contextProvider, new NullLoggerFactory());
        await dataInitialization.CreateInitialDataAsync(1, false).ConfigureAwait(false);
        using var context = contextProvider.CreateNewContext();
        this._gameConfiguration = (await context.GetAsync<GameConfiguration>().ConfigureAwait(false)).First();
    }

    /// <summary>
    /// Tests that the seals are buff items, whose products are delivered as buff, also with a duration.
    /// </summary>
    [Test]
    public void SealsAreDeliveredAsBuff()
    {
        var product = new BasicModel.CashShopProduct { ItemDefinition = this.SealOfAscension, Quantity = 1, Duration = TimeSpan.FromDays(7) };

        Assert.Multiple(() =>
        {
            Assert.That(this.SealOfAscension.IsBuffItem(), Is.True);
            Assert.That(BuffProductDelivery.GetBuffDuration(product), Is.EqualTo(TimeSpan.FromDays(7)));
            Assert.That(CashShopProductDelivery.IsDeliverable(product), Is.True);
            Assert.That(product.CanBeDelivered(), Is.False, "It isn't delivered into the inventory.");
            Assert.That(BuffProductDelivery.GetBuffDuration(new BasicModel.CashShopProduct { ItemDefinition = this.SealOfAscension, Quantity = 2 }), Is.EqualTo(TimeSpan.FromHours(1)), "Without duration: the effect's 30 minutes per seal.");
            Assert.That(BuffProductDelivery.GetBuffDuration(new BasicModel.CashShopProduct { ItemDefinition = this.SealOfAscension, Quantity = 0 }), Is.Null);
        });
    }

    /// <summary>
    /// Tests that using a seal from the cash shop storage applies its buff for the duration of the product, without
    /// putting the seal into the inventory, and that the character keeps the buff until it ends.
    /// </summary>
    /// <param name="priceSequence">The price sequence of the seal.</param>
    /// <param name="days">The days of the seal.</param>
    [TestCase(OneDaySeal, 1)]
    [TestCase(SevenDaysSeal, 7)]
    [TestCase(ThirtyDaysSeal, 30)]
    public async Task UsingASealFromTheStorageAppliesItsBuffAsync(int priceSequence, int days)
    {
        var player = await this.CreateOpenedCashShopPlayerAsync().ConfigureAwait(false);
        await this._actions.BuyAsync(player, SealPackage, priceSequence, CashShopCoinType.WCoinC).ConfigureAwait(false);
        var experienceRate = player.Attributes![Stats.ExperienceRate];

        await this._actions.UseStorageItemAsync(player, 0, priceSequence).ConfigureAwait(false);

        var duration = TimeSpan.FromDays(days);
        Mock.Get(player.ViewPlugIns.GetPlugIn<ICashShopViewPlugIn>()!).Verify(v => v.ShowUseResultAsync(CashShopUseResult.Success), Times.Once);
        Assert.Multiple(() =>
        {
            Assert.That(player.Inventory!.Items, Is.Empty, "The seal doesn't reach the inventory.");
            Assert.That(player.MagicEffectList.TryGetEffect(this.SealOfAscension.ConsumeEffect!, out var effect), Is.True);
            Assert.That(effect!.TimeLeft, Is.EqualTo(duration).Within(Tolerance));
            Assert.That(player.Attributes[Stats.ExperienceRate], Is.Not.EqualTo(experienceRate), "The experience rate of the seal applies.");
            var kept = player.SelectedCharacter!.MagicEffects.Single();
            Assert.That(kept.Definition, Is.SameAs(this.SealOfAscension.ConsumeEffect));
            Assert.That(kept.ValidUntil, Is.EqualTo(DateTime.UtcNow + duration).Within(Tolerance));
        });
        var storage = await player.PersistenceContext.GetCashShopStorageItemsAsync(player.Account!.GetId()).ConfigureAwait(false);
        Assert.That(storage, Is.Empty);
    }

    /// <summary>
    /// Tests that a seal product without duration, like the ones of the first Season 2 catalog, lasts as long as the
    /// effect of the seal.
    /// </summary>
    [Test]
    public async Task SealWithoutDurationLastsAsLongAsItsEffectAsync()
    {
        var player = await this.CreateOpenedCashShopPlayerAsync().ConfigureAwait(false);
        await this._actions.BuyAsync(player, SealPackage, HalfHourSeal, CashShopCoinType.WCoinC).ConfigureAwait(false);

        await this._actions.UseStorageItemAsync(player, 0, HalfHourSeal).ConfigureAwait(false);

        Assert.That(player.MagicEffectList.TryGetEffect(this.SealOfAscension.ConsumeEffect!, out var effect), Is.True);
        Assert.That(effect!.TimeLeft, Is.EqualTo(TimeSpan.FromMinutes(30)).Within(Tolerance));
    }

    /// <summary>
    /// Tests that a seal replaces the active seal of the same kind, its effect and the kept buff, like in the original
    /// game, whose client warns about it before.
    /// </summary>
    [Test]
    public async Task SealReplacesTheSealOfTheSameKindAsync()
    {
        var player = await this.CreateOpenedCashShopPlayerAsync().ConfigureAwait(false);
        await this._actions.BuyAsync(player, SealPackage, ThirtyDaysSeal, CashShopCoinType.WCoinC).ConfigureAwait(false);
        await this._actions.UseStorageItemAsync(player, 0, ThirtyDaysSeal).ConfigureAwait(false);
        await this._actions.BuyAsync(player, WealthSealPackage, WealthSeal, CashShopCoinType.WCoinC).ConfigureAwait(false);

        await this._actions.UseStorageItemAsync(player, 0, WealthSeal).ConfigureAwait(false);

        var seals = player.MagicEffectList.GetActiveEffectsSnapshot().Where(e => e.Definition.SubType == ExperienceSealSubType).ToList();
        Assert.Multiple(() =>
        {
            Assert.That(seals.Select(e => e.Definition), Is.EqualTo(new[] { this.SealOfWealth.ConsumeEffect }));
            Assert.That(seals.Single().TimeLeft, Is.EqualTo(TimeSpan.FromDays(1)).Within(Tolerance));
            Assert.That(player.SelectedCharacter!.MagicEffects.Select(e => e.Definition), Is.EqualTo(new[] { this.SealOfWealth.ConsumeEffect }));
        });
    }

    /// <summary>
    /// Tests that a seal in the inventory, e.g. one which was delivered there before, is used by consuming it, which
    /// applies its buff and lets the character keep it.
    /// </summary>
    [Test]
    public async Task ConsumingASealInTheInventoryAppliesItsBuffAsync()
    {
        var player = await PlayerTestHelper.CreatePlayerAsync().ConfigureAwait(false);
        var seal = new Item { Definition = this.SealOfAscension, Durability = 1 };
        await player.Inventory!.AddItemAsync(InventorySlot, seal).ConfigureAwait(false);

        await new ItemConsumeAction().HandleConsumeRequestAsync(player, InventorySlot, 0, FruitUsage.Undefined).ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(player.Inventory.GetItem(InventorySlot), Is.Null, "The seal is used up.");
            Assert.That(player.MagicEffectList.TryGetEffect(this.SealOfAscension.ConsumeEffect!, out var effect), Is.True);
            Assert.That(effect!.TimeLeft, Is.EqualTo(TimeSpan.FromMinutes(30)).Within(Tolerance));
            Assert.That(player.SelectedCharacter!.MagicEffects.Single().Definition, Is.SameAs(this.SealOfAscension.ConsumeEffect));
        });
    }

    /// <summary>
    /// Tests that the kept buffs are applied with the time they have left when the character enters the world, and
    /// that the ones which ended are forgotten.
    /// </summary>
    [Test]
    public async Task KeptBuffsAreAppliedWhenEnteringTheWorldAsync()
    {
        var player = await PlayerTestHelper.CreatePlayerAsync().ConfigureAwait(false);
        var character = player.SelectedCharacter!;
        character.MagicEffects.Add(new BasicModel.CharacterMagicEffect { Definition = this.SealOfAscension.ConsumeEffect, ValidUntil = DateTime.UtcNow.AddDays(3) });
        character.MagicEffects.Add(new BasicModel.CharacterMagicEffect { Definition = this._gameConfiguration.Items.Single(i => i.Group == 13 && i.Number == 63).ConsumeEffect, ValidUntil = DateTime.UtcNow.AddMinutes(-1) });

        await player.RestoreItemBuffsAsync().ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(player.MagicEffectList.TryGetEffect(this.SealOfAscension.ConsumeEffect!, out var effect), Is.True);
            Assert.That(effect!.TimeLeft, Is.EqualTo(TimeSpan.FromDays(3)).Within(Tolerance));
            Assert.That(character.MagicEffects.Select(e => e.Definition), Is.EqualTo(new[] { this.SealOfAscension.ConsumeEffect }), "The ended buff is forgotten.");
            Assert.That(player.MagicEffectList.GetActiveEffectsSnapshot(), Has.Count.EqualTo(1));
        });
    }

    /// <summary>
    /// Tests that a kept buff which stops by death, e.g. of a scroll, is forgotten when the character dies, while a
    /// seal is kept.
    /// </summary>
    [Test]
    public async Task BuffsWhichStopByDeathAreForgottenAsync()
    {
        var player = await PlayerTestHelper.CreatePlayerAsync().ConfigureAwait(false);
        var scroll = this._gameConfiguration.Items.Single(i => i.Group == 14 && i.Number == 72).ConsumeEffect!;
        await player.ApplyItemBuffAsync(scroll, TimeSpan.FromMinutes(30)).ConfigureAwait(false);
        await player.ApplyItemBuffAsync(this.SealOfAscension.ConsumeEffect!, TimeSpan.FromDays(1)).ConfigureAwait(false);

        await player.MagicEffectList.ClearEffectsAfterDeathAsync().ConfigureAwait(false);

        Assert.That(player.SelectedCharacter!.MagicEffects.Select(e => e.Definition), Is.EqualTo(new[] { this.SealOfAscension.ConsumeEffect }));
    }

    /// <summary>
    /// Tests that an effect can last longer than a timer can wait at once (about 24.8 days), e.g. a seal of 30 days.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task EffectOfThirtyDaysCanBeCreatedAsync()
    {
        var definition = this.SealOfAscension.ConsumeEffect!;
        await using var effect = new MagicEffect(TimeSpan.FromDays(30), definition);

        Assert.That(effect.TimeLeft, Is.EqualTo(TimeSpan.FromDays(30)).Within(Tolerance));
        Assert.That(effect.IsDisposed, Is.False);
    }

    /// <summary>
    /// Tests the VIP days of the products of the VIP pass: the duration in whole days times the quantity, or the
    /// quantity of a product without duration.
    /// </summary>
    /// <param name="days">The days of the duration.</param>
    /// <param name="hours">The additional hours of the duration.</param>
    /// <param name="quantity">The quantity.</param>
    /// <param name="expectedDays">The expected VIP days.</param>
    [TestCase(90, 0, 1, 90)]
    [TestCase(3, 0, 2, 6)]
    [TestCase(0, 0, 30, 30)]
    [TestCase(1, 12, 1, 0)]
    [TestCase(7, 0, 0, 0)]
    public void VipDaysOfTheProduct(int days, int hours, int quantity, int expectedDays)
    {
        var product = new BasicModel.CashShopProduct { Duration = TimeSpan.FromDays(days) + TimeSpan.FromHours(hours), Quantity = quantity };

        Assert.That(VipDeliveryPlugIn.GetDays(product), Is.EqualTo(expectedDays));
        Assert.That(new VipDeliveryPlugIn().CanDeliver(product), Is.EqualTo(expectedDays > 0));
    }

    private async ValueTask<Player> CreateOpenedCashShopPlayerAsync()
    {
        var player = await PlayerTestHelper.CreatePlayerAsync().ConfigureAwait(false);
        player.GameContext.FeaturePlugIns.AddPlugIn(new CashShopFeaturePlugIn { Configuration = new CashShopSettings() }, true);
        player.GameContext.Configuration.CashShopConfiguration = this.CreateConfiguration();
        player.Account!.WCoinC = 10_000;
        await player.PlayerState.TryAdvanceToAsync(PlayerState.EnteredWorld).ConfigureAwait(false);
        player.CurrentMap!.Terrain.SafezoneMap[player.Position.X, player.Position.Y] = true;
        await this._actions.OpenAsync(player).ConfigureAwait(false);
        return player;
    }

    private CashShopConfiguration CreateConfiguration()
    {
        var configuration = new BasicModel.CashShopConfiguration();
        var ascension = new BasicModel.CashShopPackage { PackageSequence = SealPackage, CoinType = CashShopCoinType.WCoinC, IsForSale = true };
        ascension.Products.Add(CreateProduct(this.SealOfAscension, SealProductSequence, OneDaySeal, 30, TimeSpan.FromDays(1)));
        ascension.Products.Add(CreateProduct(this.SealOfAscension, SealProductSequence, SevenDaysSeal, 150, TimeSpan.FromDays(7)));
        ascension.Products.Add(CreateProduct(this.SealOfAscension, SealProductSequence, ThirtyDaysSeal, 500, TimeSpan.FromDays(30)));
        ascension.Products.Add(CreateProduct(this.SealOfAscension, SealProductSequence, HalfHourSeal, 50, TimeSpan.Zero));
        configuration.Packages.Add(ascension);
        var wealth = new BasicModel.CashShopPackage { PackageSequence = WealthSealPackage, CoinType = CashShopCoinType.WCoinC, IsForSale = true };
        wealth.Products.Add(CreateProduct(this.SealOfWealth, WealthSealPackage, WealthSeal, 30, TimeSpan.FromDays(1)));
        configuration.Packages.Add(wealth);
        return configuration;
    }

    private static BasicModel.CashShopProduct CreateProduct(ItemDefinition item, int productSequence, int priceSequence, int price, TimeSpan duration)
    {
        return new BasicModel.CashShopProduct
        {
            ProductSequence = productSequence,
            PriceSequence = priceSequence,
            Price = price,
            Quantity = 1,
            Duration = duration,
            ItemDefinition = item,
        };
    }
}
