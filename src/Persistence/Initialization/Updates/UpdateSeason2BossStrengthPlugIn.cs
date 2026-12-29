// <copyright file="UpdateSeason2BossStrengthPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Updates;

using System.Runtime.InteropServices;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// Makes the bosses of a Season 2 database strong enough for full characters (32767 points in each stat and items +15),
/// and gives Kundun and Erohim a reward of their own.
/// </summary>
/// <remarks>
/// The health is based on the measured damage of a full soul master, about 700,000 per second. It's meant to last about
/// 7 minutes against 5 of them for Kundun and Erohim, 1 to 2 minutes against 2 or 3 of them for the Red Dragon and the
/// White Wizard, and 45 or 10 seconds against one of them for the golden monsters. The Golden Budge Dragon and the Golden
/// Goblin stay as they are for beginners, like Balrog, Gorgon and Ice Queen, which are needed for quests.
/// The bosses are immune to poison, because it takes a share of the current health, whoever casts it.
/// </remarks>
[PlugIn]
[Display(Name = PlugInName, Description = PlugInDescription)]
[Guid("C1F47B0D-83E6-4A5C-B2D9-60E5A8F31C74")]
public class UpdateSeason2BossStrengthPlugIn : UpdatePlugInBase
{
    /// <summary>
    /// The plug-in name.
    /// </summary>
    internal const string PlugInName = "Update Season 2: stronger bosses";

    /// <summary>
    /// The plug-in description.
    /// </summary>
    internal const string PlugInDescription = "This update raises health, damage and attack rate of Kundun, Erohim, Red Dragon, White Wizard and the golden monsters, except of Golden Budge Dragon and Golden Goblin, makes them immune to poison, and lets Kundun and Erohim drop an ancient item and jewels. Customized values of these stats are overwritten.";

    /// <summary>
    /// The maximum number of drops of a boss with a reward: an ancient item, three jewels, and two by chance.
    /// </summary>
    internal const int NumberOfRewardDrops = 6;

    /// <summary>
    /// The number of jewels which a boss drops for sure.
    /// </summary>
    internal const int GuaranteedJewels = 3;

    private const string RewardPrefix = "Boss reward: ";

    /// <summary>
    /// Gets the numbers of the bosses with a reward: Kundun and Erohim.
    /// </summary>
    internal static IReadOnlyList<short> RewardBosses { get; } = [275, 295];

    /// <summary>
    /// Gets the stats of the bosses.
    /// </summary>
    internal static IReadOnlyList<MonsterStatsCorrection> Corrections { get; } =
    [
        new(275) { MaximumHealth = 1_500_000_000, MinimumPhysicalDamage = 70000, MaximumPhysicalDamage = 90000, AttackRate = 60000, PoisonResistance = 255 }, // Kundun
        new(295) { MaximumHealth = 1_500_000_000, MinimumPhysicalDamage = 70000, MaximumPhysicalDamage = 90000, AttackRate = 60000, PoisonResistance = 255 }, // Erohim
        new(44) { MaximumHealth = 150_000_000, MinimumPhysicalDamage = 35000, MaximumPhysicalDamage = 50000, AttackRate = 50000, PoisonResistance = 255 }, // Red Dragon
        new(135) { MaximumHealth = 150_000_000, MinimumPhysicalDamage = 35000, MaximumPhysicalDamage = 50000, AttackRate = 50000, PoisonResistance = 255 }, // White Wizard
        new(53) { MaximumHealth = 30_000_000, MinimumPhysicalDamage = 20000, MaximumPhysicalDamage = 30000, AttackRate = 40000, PoisonResistance = 255 }, // Golden Titan
        new(79) { MaximumHealth = 30_000_000, MinimumPhysicalDamage = 20000, MaximumPhysicalDamage = 30000, AttackRate = 40000, PoisonResistance = 255 }, // Golden Dragon
        new(80) { MaximumHealth = 30_000_000, MinimumPhysicalDamage = 20000, MaximumPhysicalDamage = 30000, AttackRate = 40000, PoisonResistance = 255 }, // Golden Lizard King
        new(82) { MaximumHealth = 30_000_000, MinimumPhysicalDamage = 20000, MaximumPhysicalDamage = 30000, AttackRate = 40000, PoisonResistance = 255 }, // Golden Tantallos
        new(54) { MaximumHealth = 7_000_000, MinimumPhysicalDamage = 12000, MaximumPhysicalDamage = 18000, AttackRate = 30000, PoisonResistance = 255 }, // Golden Soldier
        new(81) { MaximumHealth = 7_000_000, MinimumPhysicalDamage = 12000, MaximumPhysicalDamage = 18000, AttackRate = 30000, PoisonResistance = 255 }, // Golden Vepar
        new(83) { MaximumHealth = 7_000_000, MinimumPhysicalDamage = 12000, MaximumPhysicalDamage = 18000, AttackRate = 30000, PoisonResistance = 255 }, // Golden Wheel
    ];

    /// <summary>
    /// Gets the group and number of the common jewels: Chaos, Bless, Soul and Life.
    /// </summary>
    internal static IReadOnlyList<(byte Group, short Number)> CommonJewels { get; } = [(12, 15), (14, 13), (14, 14), (14, 16)];

    /// <summary>
    /// Gets the group and number of the rare jewels: Excellent and Ancient.
    /// </summary>
    internal static IReadOnlyList<(byte Group, short Number)> RareJewels { get; } = [(14, 184), (14, 185)];

    /// <inheritdoc />
    public override string Name => PlugInName;

    /// <inheritdoc />
    public override string Description => PlugInDescription;

    /// <inheritdoc />
    public override string DataInitializationKey => VersionSeason2.DataInitialization.Id;

    /// <inheritdoc />
    public override bool IsMandatory => true;

    /// <inheritdoc />
    public override DateTime CreatedAt => new(2026, 12, 29, 18, 0, 0, DateTimeKind.Utc);

    /// <summary>
    /// Sets the stats and the rewards of the bosses.
    /// </summary>
    /// <param name="context">The persistence context.</param>
    /// <param name="gameConfiguration">The game configuration.</param>
    internal static void StrengthenBosses(IContext context, GameConfiguration gameConfiguration)
    {
        foreach (var correction in Corrections)
        {
            correction.ApplyTo(context, gameConfiguration);
        }

        var bosses = gameConfiguration.Monsters.Where(m => RewardBosses.Contains(m.Number)).ToList();
        if (bosses.Count == 0 || bosses.Any(boss => boss.DropItemGroups.Any(g => g.Description.ToString()!.StartsWith(RewardPrefix, StringComparison.Ordinal))))
        {
            return;
        }

        // A new database doesn't have the custom jewels, yet.
        AddSeason2CustomJewelsPlugIn.AddJewelItems(context, gameConfiguration);

        var rewards = new List<DropItemGroup> { CreateGroup("ancient item", 1, SpecialItemType.Ancient, []) };
        for (var i = 1; i <= GuaranteedJewels; i++)
        {
            rewards.Add(CreateGroup($"jewel {i}", 1, SpecialItemType.RandomItem, CommonJewels));
        }

        // Each of the two remaining drops is one of these or of the usual drops of the map, by the ratio of the chances.
        rewards.Add(CreateGroup("additional jewel", 0.9, SpecialItemType.RandomItem, CommonJewels));
        rewards.Add(CreateGroup("rare jewel", 0.1, SpecialItemType.RandomItem, RareJewels));

        foreach (var boss in bosses)
        {
            boss.NumberOfMaximumItemDrops = NumberOfRewardDrops;
            foreach (var reward in rewards)
            {
                boss.DropItemGroups.Add(reward);
            }
        }

        DropItemGroup CreateGroup(string description, double chance, SpecialItemType itemType, IReadOnlyList<(byte Group, short Number)> items)
        {
            var group = context.CreateNew<DropItemGroup>();
            group.Description = RewardPrefix + description;
            group.Chance = chance;
            group.ItemType = itemType;
            foreach (var item in gameConfiguration.Items.Where(i => items.Contains((i.Group, i.Number))))
            {
                group.PossibleItems.Add(item);
            }

            gameConfiguration.DropItemGroups.Add(group);
            return group;
        }
    }

    /// <inheritdoc />
    protected override ValueTask ApplyAsync(IContext context, GameConfiguration gameConfiguration)
    {
        StrengthenBosses(context, gameConfiguration);
        return ValueTask.CompletedTask;
    }
}
