// <copyright file="GameConfigurationInitializer.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.VersionSeason2;

using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.DataModel.Configuration.Items;
using MUnique.OpenMU.GameLogic.Attributes;
using MUnique.OpenMU.GameLogic.PlayerActions.Craftings;
using MUnique.OpenMU.Persistence.Initialization.CharacterClasses;
using MUnique.OpenMU.Persistence.Initialization.Items;
using MUnique.OpenMU.Persistence.Initialization.Updates;

/// <summary>
/// Initializes the game configuration for Season 2.
/// </summary>
/// <remarks>
/// Season 2 lies between 0.97d and Season 6, and nearly all of its content already exists in the data of Season 6.
/// So the Season 6 data is created and the content which was introduced after Season 2 is deactivated,
/// based on <see cref="IntroducedGameVersions"/>.
/// </remarks>
public class GameConfigurationInitializer : VersionSeasonSix.GameConfigurationInitializer
{
    /// <summary>
    /// The experience bonus of a VIP account: 30 %.
    /// </summary>
    private const float VipExperienceBonus = 0.3f;

    /// <summary>
    /// The item drop bonus of a VIP account: 20 %.
    /// </summary>
    private const float VipItemDropBonus = 0.2f;

    /// <summary>
    /// The experience rate of the server.
    /// </summary>
    private const float ExperienceRate = 600;

    /// <summary>
    /// The chance that a killed monster drops a random item: 50 %.
    /// </summary>
    private const double RandomItemDropChance = 0.5;

    /// <summary>
    /// The success rate of the chaos weapon crafting with an item of level 4.
    /// </summary>
    private const byte ChaosWeaponBaseSuccessPercent = 20;

    /// <summary>
    /// The success rate which is added for each level of an item above level 4.
    /// </summary>
    private const byte ChaosWeaponPercentPerItemLevel = 8;

    /// <summary>
    /// The success rate which is added for an item with luck.
    /// </summary>
    private const int ChaosWeaponPercentForLuck = 10;

    /// <summary>
    /// The success rate which is added for each jewel of bless or soul.
    /// </summary>
    private const byte ChaosWeaponPercentPerJewel = 5;

    /// <summary>
    /// The maximum value of a base stat (strength, agility, vitality, energy, command).
    /// </summary>
    private const float MaximumBaseStat = 32767;

    /// <summary>
    /// The experience bonus of a character with the automatic reset: -25 %.
    /// </summary>
    private const float AutoResetExperiencePenalty = -0.25f;

    /// <summary>
    /// The chance that a killed monster drops a lucky coin: 0.5 %.
    /// </summary>
    private const double LuckyCoinDropChance = UpdateSeason2LuckyCoinDropPlugIn.DropChance;

    /// <summary>
    /// The minimum character level of the items of level 380 which are activated as exception.
    /// </summary>
    private const int Level380ItemRequirement = 380;

    /// <summary>
    /// The number of the first stronger monster of Aida and Kanturu, the Bloody Orc.
    /// </summary>
    private const short StrongerMonstersFirst = 549;

    /// <summary>
    /// The number of the last stronger monster of Aida and Kanturu, the Genocider Warrior.
    /// </summary>
    private const short StrongerMonstersLast = 556;

    /// <summary>
    /// The number of the cross shield in the group of the shields.
    /// </summary>
    private const short CrossShieldNumber = 21;

    /// <summary>
    /// The maximum stack of the potions, which the NPCs sell in stacks of this size, too.
    /// </summary>
    private const byte PotionMaximumStack = byte.MaxValue;

    /// <summary>
    /// The numbers of the potions of group 14 which stack up to <see cref="PotionMaximumStack"/>: the apple, the healing
    /// and mana potions, the antidote, and the shield and complex potions.
    /// </summary>
    private static readonly short[] StackedPotionNumbers = [0, 1, 2, 3, 4, 5, 6, 8, 35, 36, 37, 38, 39, 40];

    /// <summary>
    /// Initializes a new instance of the <see cref="GameConfigurationInitializer"/> class.
    /// </summary>
    /// <param name="context">The context.</param>
    /// <param name="gameConfiguration">The game configuration.</param>
    public GameConfigurationInitializer(IContext context, GameConfiguration gameConfiguration)
        : base(context, gameConfiguration)
    {
    }

    /// <inheritdoc/>
    public override void Initialize()
    {
        base.Initialize();

        // The versions are applied by the data initialization after this initializer, too. It only sets unknown versions,
        // so applying it here already doesn't change the outcome.
        IntroducedGameVersions.Apply(this.GameConfiguration);
        GameVersionRestriction.Apply(this.GameConfiguration, GameVersion.Season2);

        // The master level was introduced in season 3.
        this.GameConfiguration.MaximumMasterLevel = 0;

        // The rates of the former server: experience 600x, and an item drops from 50 % of the monsters.
        this.GameConfiguration.ExperienceRate = ExperienceRate;
        if (this.GameConfiguration.DropItemGroups.FirstOrDefault(g => g.ItemType == SpecialItemType.RandomItem && g.Monster is null && g.PossibleItems.Count == 0) is { } randomItems)
        {
            randomItems.Chance = RandomItemDropChance;
        }

        // Like the original server, a kill gives at most one level. The season 6 client logs out by "cheat detection"
        // when it receives several level ups at once, e.g. with a high experience rate.
        this.GameConfiguration.PreventExperienceOverflow = true;
        this.ActivateLevel380Items();
        this.ActivateStrongerMonstersOfAidaAndKanturu();

        // The characters of the third class enter Blood Castle 8, Devil Square 7 and Chaos Castle 7, whose tickets
        // the merchants sell.
        UpdateSeason2MasterEventsPlugIn.ActivateMasterEvents(this.GameConfiguration);
        this.DeactivateCrossShield();

        // The lucky coin is the coin of the roulette (chat command /roleta).
        this.AddLuckyCoinDrop();

        this.RemoveLevelRequirementsOfSkills();
        this.UseItemLevelForChaosWeaponCrafting();
        this.AddVipBonuses();
        this.AddAutoResetExperiencePenalty();
        this.LimitBaseStats();

        // Before the shops are imported, which cap the stacks they sell at the maximum stack.
        this.StackPotions();
    }

    /// <summary>
    /// Determines whether the item is one of the potions which stack up to <see cref="PotionMaximumStack"/> pieces.
    /// </summary>
    /// <param name="definition">The item definition.</param>
    /// <returns><c>true</c>, if the item is such a potion.</returns>
    internal static bool IsStackedPotion(ItemDefinition definition) => definition.Group == 14 && StackedPotionNumbers.Contains(definition.Number);

    /// <summary>
    /// Initializes the cash shop of Season 2 instead of the catalog of the Season 6 client, see <see cref="CashShopInitializer"/>.
    /// </summary>
    protected override void InitializeCashShop()
    {
        new CashShopInitializer(this.Context, this.GameConfiguration).Initialize();
    }

    /// <summary>
    /// Lets the potions stack up to <see cref="PotionMaximumStack"/> pieces.
    /// </summary>
    private void StackPotions()
    {
        foreach (var potion in this.GameConfiguration.Items.Where(IsStackedPotion))
        {
            potion.Durability = PotionMaximumStack;
        }
    }

    /// <summary>
    /// Activates the lucky coin, the coin of the roulette, and lets it drop from the monsters of every map.
    /// </summary>
    private void AddLuckyCoinDrop()
    {
        if (this.GameConfiguration.Items.FirstOrDefault(i => i.Group == 14 && i.Number == 100) is not { } coin)
        {
            return;
        }

        coin.IsActive = true;
        var dropItemGroup = this.Context.CreateNew<DropItemGroup>();
        dropItemGroup.SetGuid(coin.Group, coin.Number, 2);
        dropItemGroup.Description = "Lucky coin (roulette)";
        dropItemGroup.PossibleItems.Add(coin);
        dropItemGroup.Chance = LuckyCoinDropChance;
        dropItemGroup.MinimumMonsterLevel = UpdateSeason2LuckyCoinDropPlugIn.MinimumMonsterLevel;
        dropItemGroup.MaximumMonsterLevel = byte.MaxValue;
        this.GameConfiguration.DropItemGroups.Add(dropItemGroup);
        foreach (var map in this.GameConfiguration.Maps)
        {
            map.DropItemGroups.Add(dropItemGroup);
        }
    }

    /// <summary>
    /// Removes the character level requirements of the skills, so that a character can use its skills again
    /// right after a reset. The other requirements, like energy, stay.
    /// </summary>
    private void RemoveLevelRequirementsOfSkills()
    {
        foreach (var skill in this.GameConfiguration.Skills)
        {
            foreach (var requirement in skill.Requirements.Where(r => r.Attribute == Stats.Level).ToList())
            {
                skill.Requirements.Remove(requirement);
            }
        }
    }

    /// <summary>
    /// Activates the items of level 380 of later seasons as exception, as long as an active character class can wear them.
    /// Items of classes which are not part of Season 2 (e.g. Summoner, Rage Fighter) stay inactive.
    /// </summary>
    private void ActivateLevel380Items()
    {
        var level380Items = this.GameConfiguration.Items
            .Where(item => !item.IsActive)
            .Where(item => item.Requirements.Any(r => r.Attribute == Stats.Level && r.MinimumValue >= Level380ItemRequirement))
            .Where(item => item.QualifiedCharacters.Any(c => c.IsActive));
        foreach (var item in level380Items)
        {
            item.IsActive = true;
        }
    }

    /// <summary>
    /// Activates the stronger monsters of Aida (Bloody Orc, Death Rider, Golem and Witch Queen) and Kanturu (Berserker,
    /// Kentauros, Gigantis and Genocider Warrior) as exception, because the imported spots place them, e.g. in the third
    /// area of Kanturu. Without them, these areas have no monsters.
    /// </summary>
    private void ActivateStrongerMonstersOfAidaAndKanturu()
    {
        foreach (var monster in this.GameConfiguration.Monsters.Where(m => m.Number is >= StrongerMonstersFirst and <= StrongerMonstersLast))
        {
            monster.IsActive = true;
        }
    }

    /// <summary>
    /// Deactivates the cross shield of the dark lord, which the owner doesn't want on the server: it neither drops nor
    /// is sold. It can be activated again in the admin panel.
    /// </summary>
    private void DeactivateCrossShield()
    {
        if (this.GameConfiguration.Items.FirstOrDefault(i => i.Group == (byte)ItemGroups.Shields && i.Number == CrossShieldNumber) is { } crossShield)
        {
            crossShield.IsActive = false;
        }
    }

    /// <summary>
    /// Adds the bonuses of a VIP account to all character classes. The VIP status is granted as attribute
    /// <see cref="Stats.IsVip"/> to the account, e.g. by the chat command /setvip.
    /// </summary>
    private void AddVipBonuses()
    {
        foreach (var characterClass in this.GameConfiguration.CharacterClasses)
        {
            characterClass.AttributeCombinations.Add(CharacterClassHelper.CreateAttributeRelationship(this.Context, this.GameConfiguration, Stats.BonusExperienceRate, VipExperienceBonus, Stats.IsVip));
            characterClass.AttributeCombinations.Add(CharacterClassHelper.CreateAttributeRelationship(this.Context, this.GameConfiguration, Stats.BonusItemDropRate, VipItemDropBonus, Stats.IsVip));
        }
    }

    /// <summary>
    /// Limits the base stats, which a player increases with level up points, to <see cref="MaximumBaseStat"/>.
    /// The maximum value of each base stat attribute can be changed in the admin panel, e.g. to 65000.
    /// </summary>
    private void LimitBaseStats()
    {
        var baseStats = new[] { Stats.BaseStrength, Stats.BaseAgility, Stats.BaseVitality, Stats.BaseEnergy, Stats.BaseLeadership };
        foreach (var stat in baseStats)
        {
            stat.GetPersistent(this.GameConfiguration).MaximumValue = MaximumBaseStat;
        }
    }

    /// <summary>
    /// Reduces the experience of characters with the automatic reset (chat commands /autoreset and /reset auto).
    /// The flag is a stat attribute of every class, so that it's part of the attribute system from the login on.
    /// </summary>
    private void AddAutoResetExperiencePenalty()
    {
        foreach (var characterClass in this.GameConfiguration.CharacterClasses)
        {
            if (characterClass.StatAttributes.All(s => s.Attribute != Stats.AutoResetActive))
            {
                characterClass.StatAttributes.Add(this.Context.CreateNew<StatAttributeDefinition>(Stats.AutoResetActive.GetPersistent(this.GameConfiguration), 0, false));
            }

            characterClass.AttributeCombinations.Add(CharacterClassHelper.CreateAttributeRelationship(this.Context, this.GameConfiguration, Stats.BonusExperienceRate, AutoResetExperiencePenalty, Stats.AutoResetActive));
        }
    }

    /// <summary>
    /// Lets the success rate of the chaos weapon crafting depend on the level of the items instead of their price,
    /// see <see cref="ChaosWeaponByItemLevelCrafting"/>. The values can be changed in the admin panel.
    /// </summary>
    private void UseItemLevelForChaosWeaponCrafting()
    {
        var chaosWeapon = this.GameConfiguration.Monsters
            .Where(m => m.NpcWindow == NpcWindow.ChaosMachine)
            .SelectMany(m => m.ItemCraftings)
            .First(c => c.Number == 1);
        var settings = chaosWeapon.SimpleCraftingSettings!;
        chaosWeapon.ItemCraftingHandlerClassName = typeof(ChaosWeaponByItemLevelCrafting).FullName!;
        settings.NpcPriceDivisor = 0;
        settings.SuccessPercent = ChaosWeaponBaseSuccessPercent;
        settings.MaximumSuccessPercent = 100;
        settings.SuccessPercentageAdditionForLuck = ChaosWeaponPercentForLuck;
        foreach (var requiredItem in settings.RequiredItems)
        {
            if (requiredItem.MinimumItemLevel > 0)
            {
                requiredItem.AddPercentage = ChaosWeaponPercentPerItemLevel;
            }
            else if (requiredItem.PossibleItems.Any(i => i.Name.ValueInNeutralLanguage is "Jewel of Bless" or "Jewel of Soul"))
            {
                requiredItem.AddPercentage = ChaosWeaponPercentPerJewel;
            }
            else
            {
                // The jewel of chaos is required, but doesn't raise the rate.
            }
        }
    }
}
