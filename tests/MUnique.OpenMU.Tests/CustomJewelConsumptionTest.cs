// <copyright file="CustomJewelConsumptionTest.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Tests;

using MUnique.OpenMU.AttributeSystem;
using MUnique.OpenMU.DataModel;
using MUnique.OpenMU.DataModel.Configuration.Items;
using MUnique.OpenMU.DataModel.Entities;
using MUnique.OpenMU.GameLogic;
using MUnique.OpenMU.GameLogic.Attributes;
using MUnique.OpenMU.GameLogic.PlayerActions.ItemConsumeActions;
using MUnique.OpenMU.GameLogic.PlayerActions.ItemConsumeActions.CustomJewels;
using BasicModel = MUnique.OpenMU.Persistence.BasicModel;

/// <summary>
/// Tests the custom jewels of the Season 2 server (<see cref="CustomJewelConsumeHandlerPlugInBase"/>).
/// </summary>
[TestFixture]
public class CustomJewelConsumptionTest
{
    private const byte JewelSlot = 12;

    private const byte TargetSlot = 20;

    private const int HighestOptionLevel = 7;

    private const int ExcellentOptionCount = 6;

    private const int WingOptionCount = 3;

    /// <summary>
    /// The jewel of level raises the level by one, up to +15; on a +15 item it does nothing and stays.
    /// </summary>
    [Test]
    public async ValueTask JewelOfLevelRaisesUpTo15Async()
    {
        var (player, item) = await CreatePlayerWithItemAsync().ConfigureAwait(false);
        item.Level = 14;

        Assert.That(await ConsumeAsync(new JewelOfLevelConsumeHandlerPlugIn(), player, item).ConfigureAwait(false), Is.True);
        Assert.That(item.Level, Is.EqualTo(15));
        Assert.That(await ConsumeAsync(new JewelOfLevelConsumeHandlerPlugIn(), player, item).ConfigureAwait(false), Is.False);
        Assert.That(item.Level, Is.EqualTo(15));
    }

    /// <summary>
    /// The jewels of skill and luck add their option once.
    /// </summary>
    [Test]
    public async ValueTask JewelsOfSkillAndLuckAddTheirOptionOnceAsync()
    {
        var (player, item) = await CreatePlayerWithItemAsync().ConfigureAwait(false);

        Assert.That(await ConsumeAsync(new JewelOfSkillConsumeHandlerPlugIn(), player, item).ConfigureAwait(false), Is.True);
        Assert.That(await ConsumeAsync(new JewelOfLuckConsumeHandlerPlugIn(), player, item).ConfigureAwait(false), Is.True);
        Assert.That(item.HasSkill, Is.True);
        Assert.That(item.ItemOptions.Count(o => o.ItemOption?.OptionType == ItemOptionTypes.Luck), Is.EqualTo(1));

        Assert.That(await ConsumeAsync(new JewelOfSkillConsumeHandlerPlugIn(), player, item).ConfigureAwait(false), Is.False);
        Assert.That(await ConsumeAsync(new JewelOfLuckConsumeHandlerPlugIn(), player, item).ConfigureAwait(false), Is.False);
    }

    /// <summary>
    /// The jewel of additional gives the option its highest level (+16) at once; on +16 it does nothing and stays.
    /// </summary>
    [Test]
    public async ValueTask JewelOfAdditionalGivesTheHighestLevelAtOnceAsync()
    {
        var (player, item) = await CreatePlayerWithItemAsync().ConfigureAwait(false);

        Assert.That(await ConsumeAsync(new JewelOfAdditionalConsumeHandlerPlugIn(), player, item).ConfigureAwait(false), Is.True);
        Assert.That(item.ItemOptions.Single(o => o.ItemOption?.OptionType == ItemOptionTypes.Option).Level, Is.EqualTo(HighestOptionLevel));
        Assert.That(await ConsumeAsync(new JewelOfAdditionalConsumeHandlerPlugIn(), player, item).ConfigureAwait(false), Is.False);
    }

    /// <summary>
    /// The jewel of additional raises an option which the item has already to the highest level.
    /// </summary>
    [Test]
    public async ValueTask JewelOfAdditionalRaisesAnExistingOptionToTheHighestLevelAsync()
    {
        var (player, item) = await CreatePlayerWithItemAsync().ConfigureAwait(false);
        var option = item.Definition!.PossibleItemOptions.SelectMany(o => o.PossibleOptions).Single(o => o.OptionType == ItemOptionTypes.Option);
        item.ItemOptions.Add(new BasicModel.ItemOptionLink { ItemOption = option, Level = 2 });

        Assert.That(await ConsumeAsync(new JewelOfAdditionalConsumeHandlerPlugIn(), player, item).ConfigureAwait(false), Is.True);
        Assert.That(item.ItemOptions.Single(o => o.ItemOption?.OptionType == ItemOptionTypes.Option).Level, Is.EqualTo(HighestOptionLevel));
    }

    /// <summary>
    /// The jewel of wing adds one different wing option per jewel to a wing, until the wing has all of them.
    /// </summary>
    [Test]
    public async ValueTask JewelOfWingAddsWingOptionsUntilAllAsync()
    {
        var player = await PlayerTestHelper.CreatePlayerAsync().ConfigureAwait(false);
        player.SelectedCharacter!.Attributes.Add(new StatAttribute(Stats.Level, 100));
        var wing = new BasicModel.Item { Definition = CreateWing(), Durability = 200 };
        await player.Inventory!.AddItemAsync(TargetSlot, wing).ConfigureAwait(false);

        for (var count = 1; count <= WingOptionCount; count++)
        {
            Assert.That(await ConsumeAsync(new JewelOfWingConsumeHandlerPlugIn(), player, wing).ConfigureAwait(false), Is.True);
            Assert.That(wing.ItemOptions.Where(o => o.ItemOption?.OptionType == ItemOptionTypes.Wing).Select(o => o.ItemOption!.Number).Distinct().Count(), Is.EqualTo(count));
        }

        Assert.That(await ConsumeAsync(new JewelOfWingConsumeHandlerPlugIn(), player, wing).ConfigureAwait(false), Is.False);
    }

    /// <summary>
    /// The jewel of additional gives a wing the recovery of health, when the wing can have it, at its highest level.
    /// </summary>
    [Test]
    public async ValueTask JewelOfAdditionalGivesWingsHealthRecoveryAsync()
    {
        var player = await PlayerTestHelper.CreatePlayerAsync().ConfigureAwait(false);
        player.SelectedCharacter!.Attributes.Add(new StatAttribute(Stats.Level, 100));
        var wing = new BasicModel.Item { Definition = CreateWing(), Durability = 200 };
        await player.Inventory!.AddItemAsync(TargetSlot, wing).ConfigureAwait(false);

        // The damage option comes first, so that a pick of the first or of a random option would often get it.
        for (var round = 0; round < 10; round++)
        {
            wing.ItemOptions.Clear();
            Assert.That(await ConsumeAsync(new JewelOfAdditionalConsumeHandlerPlugIn(), player, wing).ConfigureAwait(false), Is.True);
            var option = wing.ItemOptions.Single(o => o.ItemOption?.OptionType == ItemOptionTypes.Option);
            Assert.That(option.ItemOption!.PowerUpDefinition!.TargetAttribute, Is.EqualTo(Stats.HealthRecoveryMultiplier));
            Assert.That(option.Level, Is.EqualTo(HighestOptionLevel));
        }
    }

    /// <summary>
    /// The jewel of wing does nothing to an item which isn't a wing.
    /// </summary>
    [Test]
    public async ValueTask JewelOfWingDoesNothingToOtherItemsAsync()
    {
        var (player, item) = await CreatePlayerWithItemAsync().ConfigureAwait(false);

        Assert.That(await ConsumeAsync(new JewelOfWingConsumeHandlerPlugIn(), player, item).ConfigureAwait(false), Is.False);
        Assert.That(item.ItemOptions, Is.Empty);
    }

    /// <summary>
    /// The jewel of excellent adds one different excellent option per jewel, up to the configured maximum.
    /// </summary>
    [Test]
    public async ValueTask JewelOfExcellentAddsOptionsUpToTheMaximumAsync()
    {
        var (player, item) = await CreatePlayerWithItemAsync().ConfigureAwait(false);
        var handler = new JewelOfExcellentConsumeHandlerPlugIn { Configuration = new CustomJewelConfiguration { MaximumExcellentOptions = 2 } };

        Assert.That(await ConsumeAsync(handler, player, item).ConfigureAwait(false), Is.True);
        Assert.That(await ConsumeAsync(handler, player, item).ConfigureAwait(false), Is.True);
        Assert.That(await ConsumeAsync(handler, player, item).ConfigureAwait(false), Is.False);
        var options = item.ItemOptions.Where(o => o.ItemOption?.OptionType == ItemOptionTypes.Excellent).Select(o => o.ItemOption).ToList();
        Assert.That(options, Has.Count.EqualTo(2).And.Unique);
    }

    /// <summary>
    /// The jewel of ancient makes the item a part of its ancient set, with the bonus option, once.
    /// </summary>
    [Test]
    public async ValueTask JewelOfAncientMakesTheItemAncientAsync()
    {
        var (player, item) = await CreatePlayerWithItemAsync().ConfigureAwait(false);

        Assert.That(await ConsumeAsync(new JewelOfAncientConsumeHandlerPlugIn(), player, item).ConfigureAwait(false), Is.True);
        Assert.That(item.IsAncient(), Is.True);
        Assert.That(item.ItemOptions.Any(o => o.ItemOption?.OptionType == ItemOptionTypes.AncientBonus), Is.True);
        Assert.That(await ConsumeAsync(new JewelOfAncientConsumeHandlerPlugIn(), player, item).ConfigureAwait(false), Is.False);
    }

    /// <summary>
    /// The jewel of full gives everything at once: +15, skill, luck, +16 and all excellent options.
    /// </summary>
    [Test]
    public async ValueTask JewelOfFullGivesEverythingAsync()
    {
        var (player, item) = await CreatePlayerWithItemAsync().ConfigureAwait(false);

        Assert.That(await ConsumeAsync(new JewelOfFullConsumeHandlerPlugIn(), player, item).ConfigureAwait(false), Is.True);
        Assert.Multiple(() =>
        {
            Assert.That(item.Level, Is.EqualTo(15));
            Assert.That(item.HasSkill, Is.True);
            Assert.That(item.ItemOptions.Count(o => o.ItemOption?.OptionType == ItemOptionTypes.Luck), Is.EqualTo(1));
            Assert.That(item.ItemOptions.Single(o => o.ItemOption?.OptionType == ItemOptionTypes.Option).Level, Is.EqualTo(HighestOptionLevel));
            Assert.That(item.ItemOptions.Count(o => o.ItemOption?.OptionType == ItemOptionTypes.Excellent), Is.EqualTo(ExcellentOptionCount));
        });
        Assert.That(await ConsumeAsync(new JewelOfFullConsumeHandlerPlugIn(), player, item).ConfigureAwait(false), Is.False);
    }

    /// <summary>
    /// A failed jewel is used up and the item stays as it was.
    /// </summary>
    [Test]
    public async ValueTask FailedJewelIsUsedUpAndTheItemStaysAsync()
    {
        var (player, item) = await CreatePlayerWithItemAsync().ConfigureAwait(false);
        var handler = new JewelOfFullConsumeHandlerPlugIn { Configuration = new CustomJewelConfiguration { SuccessRatePercentage = 0 } };

        var jewel = await AddJewelAsync(player).ConfigureAwait(false);
        Assert.That(await handler.ConsumeItemAsync(player, jewel, item, FruitUsage.Undefined).ConfigureAwait(false), Is.True);
        Assert.That(jewel.Durability, Is.EqualTo(0), "The jewel is used up (the consume action removes it then).");
        Assert.That((item.Level, item.HasSkill, item.ItemOptions.Count), Is.EqualTo((0, false, 0)));
    }

    /// <summary>
    /// A jewel can't be used on an equipped item, nor on an item of a kind it isn't configured for; it stays.
    /// </summary>
    [Test]
    public async ValueTask JewelIsNotUsedOnEquippedItemsOrOtherKindsAsync()
    {
        var (player, item) = await CreatePlayerWithItemAsync().ConfigureAwait(false);
        var noWeapons = new JewelOfLevelConsumeHandlerPlugIn { Configuration = new CustomJewelConfiguration { OnWeapons = false } };
        Assert.That(await ConsumeAsync(noWeapons, player, item).ConfigureAwait(false), Is.False);

        await player.Inventory!.RemoveItemAsync(item).ConfigureAwait(false);
        await player.Inventory.AddItemAsync(InventoryConstants.LeftHandSlot, item).ConfigureAwait(false);
        Assert.That(await ConsumeAsync(new JewelOfLevelConsumeHandlerPlugIn(), player, item).ConfigureAwait(false), Is.False);
        Assert.That(item.Level, Is.EqualTo(0));
    }

    private static async ValueTask<bool> ConsumeAsync(CustomJewelConsumeHandlerPlugInBase handler, Player player, Item target)
    {
        var jewel = await AddJewelAsync(player).ConfigureAwait(false);
        var consumed = await handler.ConsumeItemAsync(player, jewel, target, FruitUsage.Undefined).ConfigureAwait(false);
        if (!consumed)
        {
            await player.Inventory!.RemoveItemAsync(jewel).ConfigureAwait(false);
        }

        return consumed;
    }

    private static async ValueTask<Item> AddJewelAsync(Player player)
    {
        var jewel = new BasicModel.Item
        {
            Definition = new BasicModel.ItemDefinition { Width = 1, Height = 1, Group = CustomJewelConsumeHandlerPlugInBase.ItemGroup },
            Durability = 1,
        };
        await player.Inventory!.AddItemAsync(JewelSlot, jewel).ConfigureAwait(false);
        return jewel;
    }

    private static async ValueTask<(Player Player, Item Item)> CreatePlayerWithItemAsync()
    {
        var player = await PlayerTestHelper.CreatePlayerAsync().ConfigureAwait(false);
        player.SelectedCharacter!.Attributes.Add(new StatAttribute(Stats.Level, 100));
        var item = new BasicModel.Item { Definition = CreateSword(player), Durability = 20 };
        await player.Inventory!.AddItemAsync(TargetSlot, item).ConfigureAwait(false);
        return (player, item);
    }

    private static ItemDefinition CreateWing()
    {
        var wing = new BasicModel.ItemDefinition { Group = 12, Number = 4, Width = 5, Height = 3, MaximumItemLevel = 15, Durability = 200 };
        var slot = new BasicModel.ItemSlotType();
        slot.ItemSlots.Add(InventoryConstants.WingsSlot);
        wing.ItemSlot = slot;
        wing.QualifiedCharacters.Add(new BasicModel.CharacterClass { Number = 0 });

        var wingOptions = new BasicModel.ItemOptionDefinition { MaximumOptionsPerItem = 1 };
        for (var number = 1; number <= WingOptionCount; number++)
        {
            wingOptions.PossibleOptions.Add(new BasicModel.IncreasableItemOption { OptionType = ItemOptionTypes.Wing, Number = number });
        }

        wing.PossibleItemOptions.Add(wingOptions);

        var additional = new BasicModel.ItemOptionDefinition { MaximumOptionsPerItem = 1 };
        foreach (var attribute in new[] { Stats.PhysicalBaseDmg, Stats.HealthRecoveryMultiplier })
        {
            var option = new BasicModel.IncreasableItemOption
            {
                OptionType = ItemOptionTypes.Option,
                PowerUpDefinition = new BasicModel.PowerUpDefinition { TargetAttribute = attribute },
            };
            for (var level = 2; level <= HighestOptionLevel; level++)
            {
                option.LevelDependentOptions.Add(new BasicModel.ItemOptionOfLevel { Level = level });
            }

            additional.PossibleOptions.Add(option);
        }

        wing.PossibleItemOptions.Add(additional);
        return wing;
    }

    private static ItemDefinition CreateSword(Player player)
    {
        var sword = new BasicModel.ItemDefinition { Group = 0, Number = 1, Width = 1, Height = 3, MaximumItemLevel = 15, Durability = 20 };
        var slot = new BasicModel.ItemSlotType();
        slot.ItemSlots.Add(InventoryConstants.LeftHandSlot);
        sword.ItemSlot = slot;
        sword.Skill = new BasicModel.Skill { Number = 19 };
        sword.QualifiedCharacters.Add(new BasicModel.CharacterClass { Number = 0 });

        var luck = new BasicModel.ItemOptionDefinition();
        luck.PossibleOptions.Add(new BasicModel.IncreasableItemOption { OptionType = ItemOptionTypes.Luck });
        sword.PossibleItemOptions.Add(luck);

        var additional = new BasicModel.ItemOptionDefinition();
        var damage = new BasicModel.IncreasableItemOption { OptionType = ItemOptionTypes.Option };
        for (var level = 2; level <= HighestOptionLevel; level++)
        {
            damage.LevelDependentOptions.Add(new BasicModel.ItemOptionOfLevel { Level = level });
        }

        additional.PossibleOptions.Add(damage);
        sword.PossibleItemOptions.Add(additional);

        var excellent = new BasicModel.ItemOptionDefinition { MaximumOptionsPerItem = 2 };
        for (var number = 1; number <= ExcellentOptionCount; number++)
        {
            excellent.PossibleOptions.Add(new BasicModel.IncreasableItemOption { OptionType = ItemOptionTypes.Excellent, Number = number });
        }

        sword.PossibleItemOptions.Add(excellent);

        var ancientOptions = new BasicModel.ItemOptionDefinition();
        ancientOptions.PossibleOptions.Add(new BasicModel.IncreasableItemOption { OptionType = ItemOptionTypes.AncientOption });
        var bonus = new BasicModel.IncreasableItemOption { OptionType = ItemOptionTypes.AncientBonus };
        bonus.LevelDependentOptions.Add(new BasicModel.ItemOptionOfLevel { Level = 1 });
        bonus.LevelDependentOptions.Add(new BasicModel.ItemOptionOfLevel { Level = 2 });
        var ancientSet = new BasicModel.ItemSetGroup { Options = ancientOptions };
        ancientSet.Items.Add(new BasicModel.ItemOfItemSet { ItemDefinition = sword, BonusOption = bonus, ItemSetGroup = ancientSet, AncientSetDiscriminator = 1 });
        sword.PossibleItemSetGroups.Add(ancientSet);
        return sword;
    }
}
