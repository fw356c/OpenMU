// <copyright file="CastleHuntFeeTests.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Tests;

using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.DataModel.Configuration.Items;
using MUnique.OpenMU.DataModel.Entities;
using MUnique.OpenMU.GameLogic;
using MUnique.OpenMU.GameLogic.CastleSiege;
using MUnique.OpenMU.GameLogic.CastleSiege.HuntFee;
using MUnique.OpenMU.GameLogic.NPC;
using MUnique.OpenMU.GameLogic.PlugIns;
using MUnique.OpenMU.Persistence;
using BasicModel = MUnique.OpenMU.Persistence.BasicModel;

/// <summary>
/// Tests the entry fee of the Land of Trials with coins and items, and the castle chest.
/// </summary>
[TestFixture]
public class CastleHuntFeeTests
{
    private const short GuardNumber = 220;

    /// <summary>
    /// Tests that a fee within the limits is valid, and that the limits and the allowed items are checked.
    /// </summary>
    [Test]
    public void ValidateChecksLimitsAndAllowedItems()
    {
        var configuration = new CastleHuntFeeConfiguration { MaximumWCoinC = 10, IsGoblinPointsAllowed = false };
        CastleHuntFeeItem Bless(byte quantity) => new(14, 13, 0, quantity);

        Assert.Multiple(() =>
        {
            Assert.That(CastleHuntFeeService.Validate(new CastleHuntFee(1000, 10, 0, 0, [Bless(10)]), configuration), Is.EqualTo(CastleHuntFeeSetResult.Success));
            Assert.That(CastleHuntFeeService.Validate(new CastleHuntFee(0, 11, 0, 0, []), configuration), Is.EqualTo(CastleHuntFeeSetResult.Invalid));
            Assert.That(CastleHuntFeeService.Validate(new CastleHuntFee(0, 0, 0, 1, []), configuration), Is.EqualTo(CastleHuntFeeSetResult.Invalid), "goblin points not allowed");
            Assert.That(CastleHuntFeeService.Validate(new CastleHuntFee(-1, 0, 0, 0, []), configuration), Is.EqualTo(CastleHuntFeeSetResult.Invalid));
            Assert.That(CastleHuntFeeService.Validate(new CastleHuntFee(configuration.MaximumZen + 1, 0, 0, 0, []), configuration), Is.EqualTo(CastleHuntFeeSetResult.Invalid));
            Assert.That(CastleHuntFeeService.Validate(new CastleHuntFee(0, 0, 0, 0, [Bless(11)]), configuration), Is.EqualTo(CastleHuntFeeSetResult.Invalid), "over the maximum quantity");
            Assert.That(CastleHuntFeeService.Validate(new CastleHuntFee(0, 0, 0, 0, [Bless(0)]), configuration), Is.EqualTo(CastleHuntFeeSetResult.Invalid), "quantity zero");
            Assert.That(CastleHuntFeeService.Validate(new CastleHuntFee(0, 0, 0, 0, [Bless(1), Bless(2)]), configuration), Is.EqualTo(CastleHuntFeeSetResult.Invalid), "duplicate");
            Assert.That(CastleHuntFeeService.Validate(new CastleHuntFee(0, 0, 0, 0, [new(0, 1, 0, 1)]), configuration), Is.EqualTo(CastleHuntFeeSetResult.ItemNotAllowed));
            Assert.That(CastleHuntFeeService.Validate(new CastleHuntFee(0, 0, 0, 0, [new(14, 13, 1, 1)]), configuration), Is.EqualTo(CastleHuntFeeSetResult.ItemNotAllowed), "other level");
            Assert.That(
                CastleHuntFeeService.Validate(new CastleHuntFee(0, 0, 0, 0, [Bless(1), new(14, 14, 0, 1), new(12, 15, 0, 1), new(14, 16, 0, 1), new(14, 22, 0, 1)]), configuration),
                Is.EqualTo(CastleHuntFeeSetResult.Invalid),
                "more than four items");
        });
    }

    /// <summary>
    /// Tests that only the guild master of the castle owner sets the fee, and that the version increases.
    /// </summary>
    [Test]
    public async ValueTask SetIsRefusedForOthersAndIncreasesTheVersionAsync()
    {
        var fixture = await CreateFixtureAsync().ConfigureAwait(false);
        var action = new CastleHuntFeeAction();
        var fee = new CastleHuntFee(50_000, 5, 0, 0, [new(14, 13, 0, 2)]);
        var version = fixture.Context.SiegeData.HuntFeeVersion;

        var visitorResult = await action.SetAsync(fixture.Visitor, fixture.Context, fee, true).ConfigureAwait(false);
        var ownerResult = await action.SetAsync(fixture.Owner, fixture.Context, fee, true).ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(visitorResult, Is.EqualTo(CastleHuntFeeSetResult.NotOwnerGuildMaster));
            Assert.That(ownerResult, Is.EqualTo(CastleHuntFeeSetResult.Success));
            Assert.That(fixture.Context.SiegeData.HuntFeeVersion, Is.EqualTo(version + 1));
            Assert.That(fixture.Context.SiegeData.TaxHunt, Is.EqualTo(50_000));
            Assert.That(fixture.Context.SiegeData.HuntFeeWCoinC, Is.EqualTo(5));
            Assert.That(fixture.Context.SiegeData.IsHuntZoneEnabled, Is.True);
            Assert.That(fixture.Context.HuntFeeItems, Is.EquivalentTo(fee.Items));
        });
    }

    /// <summary>
    /// Tests that the fee can't be set when the feature is disabled.
    /// </summary>
    [Test]
    public async ValueTask SetIsRefusedWhenDisabledAsync()
    {
        var fixture = await CreateFixtureAsync(enableFeature: false).ConfigureAwait(false);
        var result = await new CastleHuntFeeAction().SetAsync(fixture.Owner, fixture.Context, new CastleHuntFee(1, 0, 0, 0, []), true).ConfigureAwait(false);
        Assert.That(result, Is.EqualTo(CastleHuntFeeSetResult.Disabled));
    }

    /// <summary>
    /// Tests that nothing is taken when the account of the player doesn't have enough coins.
    /// </summary>
    [Test]
    public async ValueTask NotEnoughCoinsTakesNothingAsync()
    {
        var fixture = await CreateFixtureAsync().ConfigureAwait(false);
        SetFee(fixture, 1000, wcoinC: 10, items: [new(14, 13, 0, 1)]);
        fixture.Visitor.Money = 5000;
        fixture.Visitor.Account!.WCoinC = 9;
        await AddItemAsync(fixture.Visitor, fixture.Bless).ConfigureAwait(false);

        var result = await CastleHuntFeeService.TryChargeAsync(fixture.Visitor, fixture.Context, fixture.Configuration, fixture.Context.SiegeData.HuntFeeVersion).ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(result, Is.EqualTo(CastleHuntZoneEnterResult.NotEnoughCoins));
            Assert.That(fixture.Visitor.Money, Is.EqualTo(5000));
            Assert.That(fixture.Visitor.Account.WCoinC, Is.EqualTo(9));
            Assert.That(fixture.Visitor.Inventory!.Items.Count(), Is.EqualTo(1));
            Assert.That(fixture.Context.SiegeData.TributeMoney, Is.Zero);
        });
    }

    /// <summary>
    /// Tests that nothing is taken when the player doesn't have all items.
    /// </summary>
    [Test]
    public async ValueTask MissingItemsTakesNothingAsync()
    {
        var fixture = await CreateFixtureAsync().ConfigureAwait(false);
        SetFee(fixture, 1000, wcoinC: 10, items: [new(14, 13, 0, 2)]);
        fixture.Visitor.Money = 5000;
        fixture.Visitor.Account!.WCoinC = 100;
        await AddItemAsync(fixture.Visitor, fixture.Bless).ConfigureAwait(false);

        var result = await CastleHuntFeeService.TryChargeAsync(fixture.Visitor, fixture.Context, fixture.Configuration, null).ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(result, Is.EqualTo(CastleHuntZoneEnterResult.MissingItems));
            Assert.That(fixture.Visitor.Money, Is.EqualTo(5000));
            Assert.That(fixture.Visitor.Account.WCoinC, Is.EqualTo(100));
            Assert.That(fixture.Visitor.Inventory!.Items.Count(), Is.EqualTo(1));
            Assert.That(fixture.Context.SiegeData.ChestWCoinC, Is.Zero);
        });
    }

    /// <summary>
    /// Tests that a paid fee moves the zen to the tribute, the coins to the coin vault and the items to the castle chest.
    /// </summary>
    [Test]
    public async ValueTask PaidFeeGoesToTributeCoinVaultAndChestAsync()
    {
        var fixture = await CreateFixtureAsync().ConfigureAwait(false);
        SetFee(fixture, 1000, wcoinC: 10, goblinPoints: 20, items: [new(14, 13, 0, 2), new(14, 14, 0, 2)]);
        fixture.Visitor.Money = 5000;
        fixture.Visitor.Account!.WCoinC = 15;
        fixture.Visitor.Account.GoblinPoints = 20;
        await AddItemAsync(fixture.Visitor, fixture.Bless).ConfigureAwait(false);
        await AddItemAsync(fixture.Visitor, fixture.Bless).ConfigureAwait(false);
        var soulStack = await AddItemAsync(fixture.Visitor, fixture.SoulStack, 5).ConfigureAwait(false);

        var result = await CastleHuntFeeService.TryChargeAsync(fixture.Visitor, fixture.Context, fixture.Configuration, fixture.Context.SiegeData.HuntFeeVersion).ConfigureAwait(false);
        var chestItems = await GetChestItemsAsync(fixture).ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(result, Is.EqualTo(CastleHuntZoneEnterResult.Success));
            Assert.That(fixture.Visitor.Money, Is.EqualTo(4000));
            Assert.That(fixture.Visitor.Account.WCoinC, Is.EqualTo(5));
            Assert.That(fixture.Visitor.Account.GoblinPoints, Is.Zero);
            Assert.That(fixture.Visitor.Inventory!.Items.Single(), Is.SameAs(soulStack));
            Assert.That(soulStack.Durability, Is.EqualTo(3));
            Assert.That(fixture.Context.SiegeData.TributeMoney, Is.EqualTo(1000));
            Assert.That(fixture.Context.SiegeData.ChestWCoinC, Is.EqualTo(10));
            Assert.That(fixture.Context.SiegeData.ChestGoblinPoints, Is.EqualTo(20));
            Assert.That(chestItems.Count(i => i.Definition == fixture.Bless), Is.EqualTo(2));
            Assert.That(chestItems.Single(i => i.Definition == fixture.SoulStack).Durability, Is.EqualTo(2));
            Assert.That(chestItems.Select(i => i.ItemSlot).Distinct().Count(), Is.EqualTo(3));
        });
    }

    /// <summary>
    /// Tests that the owner alliance enters for free.
    /// </summary>
    [Test]
    public async ValueTask OwnerEntersForFreeAsync()
    {
        var fixture = await CreateFixtureAsync().ConfigureAwait(false);
        SetFee(fixture, 1000, wcoinC: 10);
        fixture.Owner.Money = 5000;

        var result = await CastleHuntFeeService.TryChargeAsync(fixture.Owner, fixture.Context, fixture.Configuration, null).ConfigureAwait(false);

        Assert.That(result, Is.EqualTo(CastleHuntZoneEnterResult.Success));
        Assert.That(fixture.Owner.Money, Is.EqualTo(5000));
    }

    /// <summary>
    /// Tests that a full castle chest refuses the entry before anything is taken.
    /// </summary>
    [Test]
    public async ValueTask FullChestTakesNothingAsync()
    {
        var fixture = await CreateFixtureAsync().ConfigureAwait(false);
        fixture.Configuration.ChestCapacity = 1;
        SetFee(fixture, 1000, items: [new(14, 13, 0, 2)]);
        fixture.Visitor.Money = 5000;
        await AddItemAsync(fixture.Visitor, fixture.Bless).ConfigureAwait(false);
        await AddItemAsync(fixture.Visitor, fixture.Bless).ConfigureAwait(false);

        var result = await CastleHuntFeeService.TryChargeAsync(fixture.Visitor, fixture.Context, fixture.Configuration, null).ConfigureAwait(false);

        Assert.Multiple(async () =>
        {
            Assert.That(result, Is.EqualTo(CastleHuntZoneEnterResult.Other));
            Assert.That(fixture.Visitor.Money, Is.EqualTo(5000));
            Assert.That(fixture.Visitor.Inventory!.Items.Count(), Is.EqualTo(2));
            Assert.That(await GetChestItemsAsync(fixture).ConfigureAwait(false), Is.Empty);
        });
    }

    /// <summary>
    /// Tests that the entry is refused when the fee changed since the client showed it.
    /// </summary>
    [Test]
    public async ValueTask ChangedFeeVersionIsRefusedAsync()
    {
        var fixture = await CreateFixtureAsync().ConfigureAwait(false);
        SetFee(fixture, 1000);
        fixture.Visitor.Money = 5000;

        var result = await CastleHuntFeeService.TryChargeAsync(fixture.Visitor, fixture.Context, fixture.Configuration, fixture.Context.SiegeData.HuntFeeVersion - 1).ConfigureAwait(false);

        Assert.That(result, Is.EqualTo(CastleHuntZoneEnterResult.FeeChanged));
        Assert.That(fixture.Visitor.Money, Is.EqualTo(5000));
    }

    /// <summary>
    /// Tests that the guild master of the castle owner takes items into the inventory and coins into the account,
    /// and that others are refused.
    /// </summary>
    [Test]
    public async ValueTask ChestWithdrawalAsync()
    {
        var fixture = await CreateFixtureAsync().ConfigureAwait(false);
        SetFee(fixture, 0, wcoinP: 7, items: [new(14, 13, 0, 1)]);
        fixture.Visitor.Account!.WCoinP = 7;
        await AddItemAsync(fixture.Visitor, fixture.Bless).ConfigureAwait(false);
        Assert.That(
            await CastleHuntFeeService.TryChargeAsync(fixture.Visitor, fixture.Context, fixture.Configuration, null).ConfigureAwait(false),
            Is.EqualTo(CastleHuntZoneEnterResult.Success));
        var slot = (await GetChestItemsAsync(fixture).ConfigureAwait(false)).Single().ItemSlot;
        var action = new CastleChestAction();
        SetSeniorOpened(fixture.Owner);
        SetSeniorOpened(fixture.Visitor);
        fixture.Owner.Account!.WCoinP = 1;

        var visitorResult = await action.TakeItemAsync(fixture.Visitor, fixture.Context, slot).ConfigureAwait(false);
        var tooMuchResult = await action.TakeCoinsAsync(fixture.Owner, fixture.Context, CastleHuntFeeCoinType.WCoinP, 8).ConfigureAwait(false);
        var itemResult = await action.TakeItemAsync(fixture.Owner, fixture.Context, slot).ConfigureAwait(false);
        var coinResult = await action.TakeCoinsAsync(fixture.Owner, fixture.Context, CastleHuntFeeCoinType.WCoinP, 7).ConfigureAwait(false);
        var emptyResult = await action.TakeItemAsync(fixture.Owner, fixture.Context, slot).ConfigureAwait(false);

        Assert.Multiple(async () =>
        {
            Assert.That(visitorResult, Is.EqualTo(CastleChestResult.NotOwnerGuildMaster));
            Assert.That(tooMuchResult, Is.EqualTo(CastleChestResult.Invalid));
            Assert.That(itemResult, Is.EqualTo(CastleChestResult.Success));
            Assert.That(coinResult, Is.EqualTo(CastleChestResult.Success));
            Assert.That(emptyResult, Is.EqualTo(CastleChestResult.Invalid));
            Assert.That(fixture.Owner.Inventory!.Items.Single().Definition, Is.SameAs(fixture.Bless));
            Assert.That(fixture.Owner.Account.WCoinP, Is.EqualTo(8));
            Assert.That(fixture.Context.SiegeData.ChestWCoinP, Is.Zero);
            Assert.That(await GetChestItemsAsync(fixture).ConfigureAwait(false), Is.Empty);
        });
    }

    private static void SetFee(Fixture fixture, int zen, int wcoinC = 0, int wcoinP = 0, int goblinPoints = 0, IReadOnlyList<CastleHuntFeeItem>? items = null)
    {
        var data = fixture.Context.SiegeData;
        data.TaxHunt = zen;
        data.HuntFeeWCoinC = wcoinC;
        data.HuntFeeWCoinP = wcoinP;
        data.HuntFeeGoblinPoints = goblinPoints;
        data.IsHuntZoneEnabled = true;
        fixture.Context.HuntFeeItems = items ?? [];
        CastleHuntFeeService.IncrementFeeVersion(data);
    }

    private static async ValueTask<Item> AddItemAsync(Player player, ItemDefinition definition, double durability = 1)
    {
        var item = new BasicModel.Item { Definition = definition, Durability = durability };
        Assert.That(await player.Inventory!.AddItemAsync(item).ConfigureAwait(false), Is.True);
        return item;
    }

    private static async ValueTask<List<Item>> GetChestItemsAsync(Fixture fixture)
    {
        return await fixture.Context.RunWithPersistentDataAsync(
            (_, data) => ValueTask.FromResult(data.Chest?.Items.ToList() ?? [])).ConfigureAwait(false);
    }

    private static void SetSeniorOpened(Player player)
    {
        player.OpenedNpc = new NonPlayerCharacter(null!, new MonsterDefinition { NpcWindow = NpcWindow.CastleSeniorNPC }, null!);
    }

    private static async ValueTask<Fixture> CreateFixtureAsync(bool enableFeature = true)
    {
        var economy = await CastleSiegeEconomyTests.CreateFixtureAsync().ConfigureAwait(false);
        var gameConfiguration = economy.GameServerContext.Configuration;
        var bless = new BasicModel.ItemDefinition { Group = 14, Number = 13, Width = 1, Height = 1, Durability = 1, Name = "Jewel of Bless" };
        var soulStack = new BasicModel.ItemDefinition { Group = 14, Number = 14, Width = 1, Height = 1, Durability = 10, Name = "Jewel of Soul" };
        gameConfiguration.Items.Add(bless);
        gameConfiguration.Items.Add(soulStack);

        var guard = new BasicModel.MonsterDefinition { Number = GuardNumber };
        var guardPlugIn = new CastleSiegeLandOfTrialsGuardTalkPlugIn { Configuration = new NpcTalkPlugInConfiguration { Npc = guard } };
        economy.GameServerContext.PlugInManager.RegisterPlugInAtPlugInPoint<IPlayerTalkToNpcPlugIn>(guardPlugIn);
        economy.Owner.OpenedNpc = new NonPlayerCharacter(null!, guard, null!);
        economy.Visitor.OpenedNpc = new NonPlayerCharacter(null!, guard, null!);

        var configuration = new CastleHuntFeeConfiguration();
        if (enableFeature)
        {
            economy.GameServerContext.FeaturePlugIns.AddPlugIn(new CastleHuntFeeFeaturePlugIn { Configuration = configuration }, true);
        }
        else
        {
            economy.GameServerContext.PlugInManager.DeactivatePlugIn<CastleHuntFeeFeaturePlugIn>();
        }

        return new Fixture(economy.Context, economy.Owner, economy.Visitor, configuration, bless, soulStack);
    }

    private sealed record Fixture(
        CastleSiegeContext Context,
        Player Owner,
        Player Visitor,
        CastleHuntFeeConfiguration Configuration,
        ItemDefinition Bless,
        ItemDefinition SoulStack);
}
