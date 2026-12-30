// <copyright file="UpdateSeason2BossStrengthPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Updates;

using System.Runtime.InteropServices;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// Makes the bosses of a Season 2 database strong enough for full characters (32767 points in each stat and items +15),
/// and gives the bosses the rewards for it.
/// </summary>
/// <remarks>
/// The health is based on the measured damage of a full soul master, about 700,000 per second. It's meant to last about
/// 7 minutes against 5 of them for Kundun and Erohim, 1 to 2 minutes against 2 or 3 of them for the Red Dragon and the
/// White Wizard, and 45 or 10 seconds against one of them for the golden monsters. The Golden Budge Dragon and the Golden
/// Goblin stay as they are for beginners, like Balrog, Gorgon and Ice Queen, which are needed for quests.
/// Nightmare and Balgass appear in events with a time limit: about 5 minutes of the 20 of the Nightmare battle in Kanturu,
/// and 2 to 3 of the 5 minutes which remain in Crywolf when Balgass appears. Balgass acts every second and mostly hits
/// everybody around him, so his single hits are weaker.
/// The bosses are immune to poison, because it takes a share of the current health, whoever casts it.
/// The rewards follow the ones of the former server (EventItemBag files), with the items which Season 2 has: excellent items
/// of level 380 for Kundun, Erohim, Nightmare and Balgass, packed jewels for Red Dragon and White Wizard, boxes of Kundun for the golden monsters.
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
    internal const string PlugInDescription = "This update raises health, damage and attack rate of Kundun, Erohim, Nightmare, Balgass, Red Dragon, White Wizard and the golden monsters, except of Golden Budge Dragon and Golden Goblin, makes them immune to poison, and raises their drops: ancient and excellent items of level 380 and jewels from Kundun, Erohim, Nightmare and Balgass, packed jewels from Red Dragon and White Wizard, boxes of Kundun from Golden Soldier, Vepar, Wheel and Dragon. Customized values of these stats, and the guaranteed drops of Red Dragon and White Wizard, are overwritten.";

    /// <summary>
    /// The number of drops of the bosses with a reward by chance, in addition to the guaranteed ones.
    /// </summary>
    internal const int DropsByChance = 2;

    /// <summary>
    /// The number of jewels which a boss drops for sure.
    /// </summary>
    internal const int GuaranteedJewels = 3;

    /// <summary>
    /// The start of the descriptions of the drop groups of the bosses.
    /// </summary>
    internal const string RewardPrefix = "Boss reward: ";

    private const short Kundun = 275;

    private const short Erohim = 295;

    private const short Nightmare = 361;

    private const short Balgass = 349;

    private const short RedDragon = 44;

    private const short WhiteWizard = 135;

    private const short GoldenDragon = 79;

    /// <summary>
    /// Gets the numbers of the bosses with excellent items of level 380: Kundun, Erohim, Nightmare and Balgass. All but Balgass drop an ancient item, too.
    /// </summary>
    internal static IReadOnlyList<short> RewardBosses { get; } = [Kundun, Erohim, Nightmare, Balgass];

    /// <summary>
    /// Gets the stats of the bosses.
    /// </summary>
    internal static IReadOnlyList<MonsterStatsCorrection> Corrections { get; } =
    [
        new(275) { MaximumHealth = 1_500_000_000, MinimumPhysicalDamage = 70000, MaximumPhysicalDamage = 90000, AttackRate = 60000, PoisonResistance = 255 }, // Kundun
        new(295) { MaximumHealth = 1_500_000_000, MinimumPhysicalDamage = 70000, MaximumPhysicalDamage = 90000, AttackRate = 60000, PoisonResistance = 255 }, // Erohim
        new(361) { MaximumHealth = 1_000_000_000, MinimumPhysicalDamage = 50000, MaximumPhysicalDamage = 70000, AttackRate = 60000, PoisonResistance = 255 }, // Nightmare
        new(349) { MaximumHealth = 500_000_000, MinimumPhysicalDamage = 20000, MaximumPhysicalDamage = 30000, AttackRate = 40000, PoisonResistance = 255 }, // Balgass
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

    /// <summary>
    /// Gets the group and number of the items of level 380 of the classes of Season 2.
    /// </summary>
    internal static IReadOnlyList<(byte Group, short Number)> Level380Items { get; } =
    [
        (0, 22), (0, 23), (2, 14), (4, 21), (5, 12), // Bone Blade, Explosion Blade, Soleil Scepter, Sylph Wind Bow, Grand Viper Staff
        (7, 29), (8, 29), (9, 29), (10, 29), (11, 29), // Dragon Knight
        (7, 30), (8, 30), (9, 30), (10, 30), (11, 30), // Venom Mist
        (7, 31), (8, 31), (9, 31), (10, 31), (11, 31), // Sylphid Ray
        (8, 32), (9, 32), (10, 32), (11, 32), // Volcano
        (7, 33), (8, 33), (9, 33), (10, 33), (11, 33), // Sunlight
    ];

    /// <summary>
    /// Gets the group and number of the packed jewels: Bless, Soul, Life, Creation, Guardian, Gemstone, Chaos, lower and
    /// higher refine stone. A pack has 10 of them at level 0, and 10 more with each level.
    /// </summary>
    internal static IReadOnlyList<(byte Group, short Number)> PackedJewels { get; } = [(12, 30), (12, 31), (12, 136), (12, 137), (12, 138), (12, 139), (12, 141), (12, 142), (12, 143)];

    /// <summary>
    /// Gets the item levels of the boxes of Kundun which the golden monsters drop in addition: 8 is +1, 9 is +2, 10 is +3.
    /// The Golden Dragon already drops one of +3.
    /// </summary>
    internal static IReadOnlyDictionary<short, byte[]> AdditionalBoxes { get; } = new Dictionary<short, byte[]>
    {
        { 54, [8] }, // Golden Soldier
        { 81, [9] }, // Golden Vepar
        { 83, [10] }, // Golden Wheel
        { GoldenDragon, [10, 9] },
    };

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

        // A new database doesn't have the custom jewels, yet.
        AddSeason2CustomJewelsPlugIn.AddJewelItems(context, gameConfiguration);

        AddBossRewards(Kundun, true, 2, 4);
        AddBossRewards(Erohim, true, 2);
        AddBossRewards(Nightmare, true, 2);
        AddBossRewards(Balgass, false, 2);

        // The packs replace the single jewel.
        AddRewards(RedDragon, true, 0, () => [CreateGroup("packed jewels", 1, SpecialItemType.RandomItem, PackedJewels, 0)]);
        AddRewards(WhiteWizard, true, 0, () => [CreateGroup("packed jewels", 1, SpecialItemType.RandomItem, PackedJewels, 1)]);

        foreach (var (number, levels) in AdditionalBoxes)
        {
            AddRewards(number, false, 0, () => levels.Select(level => CreateGroup($"box of Kundun +{level - 7}", 1, SpecialItemType.RandomItem, [(14, 11)], level)));
        }

        void AddBossRewards(short number, bool dropsAncient, params byte[] excellentLevels)
        {
            AddRewards(number, false, DropsByChance, () =>
            [
                .. dropsAncient ? [CreateGroup("ancient item", 1, SpecialItemType.Ancient, [])] : Array.Empty<DropItemGroup>(),
                .. excellentLevels.Select(level => CreateGroup($"excellent item +{level}", 1, SpecialItemType.Excellent, Level380Items, level)),
                .. Enumerable.Range(1, GuaranteedJewels).Select(i => CreateGroup($"jewel {i}", 1, SpecialItemType.RandomItem, CommonJewels)),

                // Each of the remaining drops is one of these or of the usual drops of the map, by the ratio of the chances.
                CreateGroup("additional jewel", 0.9, SpecialItemType.RandomItem, CommonJewels),
                CreateGroup("rare jewel", 0.1, SpecialItemType.RandomItem, RareJewels),
            ]);
        }

        void AddRewards(short number, bool replace, int dropsByChance, Func<IEnumerable<DropItemGroup>> createRewards)
        {
            if (gameConfiguration.Monsters.FirstOrDefault(m => m.Number == number) is not { } boss
                || boss.DropItemGroups.Any(g => g.Description.ToString()!.StartsWith(RewardPrefix, StringComparison.Ordinal)))
            {
                return;
            }

            if (replace)
            {
                foreach (var group in boss.DropItemGroups.Where(g => g.Chance >= 1).ToList())
                {
                    boss.DropItemGroups.Remove(group);
                }
            }

            foreach (var reward in createRewards())
            {
                boss.DropItemGroups.Add(reward);
            }

            boss.NumberOfMaximumItemDrops = boss.DropItemGroups.Count(g => g.Chance >= 1) + dropsByChance;
        }

        DropItemGroup CreateGroup(string description, double chance, SpecialItemType itemType, IReadOnlyList<(byte Group, short Number)> items, byte? itemLevel = null)
        {
            var group = context.CreateNew<DropItemGroup>();
            group.Description = RewardPrefix + description;
            group.Chance = chance;
            group.ItemType = itemType;
            group.ItemLevel = itemLevel;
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
