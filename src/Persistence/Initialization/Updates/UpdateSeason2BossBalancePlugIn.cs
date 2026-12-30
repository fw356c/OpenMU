// <copyright file="UpdateSeason2BossBalancePlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Updates;

using System.Runtime.InteropServices;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.DataModel.Configuration.Items;
using MUnique.OpenMU.GameLogic;
using MUnique.OpenMU.GameLogic.Attributes;
using MUnique.OpenMU.GameLogic.PlayerActions.Craftings;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// Lowers the health which <see cref="UpdateSeason2BossStrengthPlugIn"/> gave the bosses of a Season 2 database, and
/// changes what they drop by chance: complete excellent items, talismans of the second and third wings, custom jewels or
/// packs of ten jewels, but no common item. Lucky coins replace the guaranteed jewels. The hands of Maya in the Kanturu event drop nothing anymore, and items of
/// level 380 and above are left to the bosses and other explicit rewards.
/// </summary>
[PlugIn]
[Display(Name = PlugInName, Description = PlugInDescription)]
[Guid("5E90C3A7-2D18-4B6F-9C4E-A7315F0D82B6")]
public class UpdateSeason2BossBalancePlugIn : UpdatePlugInBase
{
    /// <summary>
    /// The plug-in name.
    /// </summary>
    internal const string PlugInName = "Update Season 2: less boss health, better drops by chance";

    /// <summary>
    /// The plug-in description.
    /// </summary>
    internal const string PlugInDescription = "This update lowers the current health of Kundun, Erohim, Nightmare, Balgass, Red Dragon, White Wizard and the stronger golden monsters by 30 percent. The two drops by chance of Kundun, Erohim, Nightmare and Balgass are complete excellent items, talismans of the second and third wings, custom jewels or packs of 10 jewels, and a stack of 20 lucky coins replaces their three guaranteed jewels. Both hands of Maya in the Kanturu event drop nothing anymore, and the items which require level 380 or more are removed from the random drops of the monsters. Drop groups with these items, like the ones of the bosses, keep them.";

    /// <summary>
    /// The percentage of the health which the bosses keep.
    /// </summary>
    internal const int RemainingHealthPercentage = 70;

    /// <summary>
    /// The number of lucky coins which a boss drops for sure.
    /// </summary>
    internal const byte GuaranteedCoins = 20;

    /// <summary>
    /// The minimum character level of the items which common monsters don't drop.
    /// </summary>
    internal const int RewardItemLevel = 380;

    /// <summary>
    /// The item group of shields.
    /// </summary>
    private const byte ShieldGroup = 6;

    /// <summary>
    /// The last item group of the pieces of a set, the boots.
    /// </summary>
    private const byte LastArmorGroup = 11;

    /// <summary>
    /// Gets the numbers of the left and the right hand of Maya.
    /// </summary>
    internal static IReadOnlyList<short> MayaHands { get; } = [362, 363];

    /// <summary>
    /// Gets the chances of each of the drops by chance of a boss, in percent. The rest are packs of ten jewels.
    /// </summary>
    internal static IReadOnlyDictionary<short, DropChances> ChancesOfBosses { get; } = new Dictionary<short, DropChances>
    {
        { 275, new(5, 3, 5, 5) }, // Kundun
        { 295, new(3, 2, 4, 5) }, // Erohim
        { 361, new(3, 2, 4, 5) }, // Nightmare
        { 349, new(3, 2, 4, 5) }, // Balgass
    };

    /// <summary>
    /// Gets the group and number of the custom jewels which the bosses drop: Level, Skill, Luck, Additional, Excellent,
    /// Ancient and Wing. The Jewel of Full isn't one of them.
    /// </summary>
    internal static IReadOnlyList<(byte Group, short Number)> CustomJewels { get; } = [(14, 180), (14, 181), (14, 182), (14, 183), (14, 184), (14, 185), (14, 187)];

    /// <inheritdoc />
    public override string Name => PlugInName;

    /// <inheritdoc />
    public override string Description => PlugInDescription;

    /// <inheritdoc />
    public override string DataInitializationKey => VersionSeason2.DataInitialization.Id;

    /// <inheritdoc />
    public override bool IsMandatory => true;

    /// <inheritdoc />
    public override DateTime CreatedAt => new(2026, 12, 30, 0, 0, 0, DateTimeKind.Utc);

    /// <summary>
    /// Lowers the health of the bosses, changes their drops, and removes the drops of the hands of Maya and the random
    /// drops of the items of level 380.
    /// </summary>
    /// <param name="context">The persistence context.</param>
    /// <param name="gameConfiguration">The game configuration.</param>
    internal static async ValueTask BalanceBossesAsync(IContext context, GameConfiguration gameConfiguration)
    {
        var bossNumbers = UpdateSeason2BossStrengthPlugIn.Corrections.Select(c => c.Number).ToHashSet();
        foreach (var boss in gameConfiguration.Monsters.Where(m => bossNumbers.Contains(m.Number)))
        {
            if (boss.Attributes.FirstOrDefault(a => a.AttributeDefinition?.Id == Stats.MaximumHealth.Id) is { } health)
            {
                health.Value = MathF.Round(health.Value * RemainingHealthPercentage / 100);
            }
        }

        foreach (var hand in gameConfiguration.Monsters.Where(m => MayaHands.Contains(m.Number)))
        {
            // This includes the drops of the map.
            hand.NumberOfMaximumItemDrops = 0;
        }

        foreach (var item in gameConfiguration.Items.Where(IsRewardItem))
        {
            item.DropsFromMonsters = false;
        }

        // A new database may not have the talismans, yet.
        AddSeason2WingTalismansPlugIn.AddTalismans(context, gameConfiguration);
        foreach (var (number, chances) in ChancesOfBosses)
        {
            if (gameConfiguration.Monsters.FirstOrDefault(m => m.Number == number) is { } boss)
            {
                await ReplaceJewelsAndDropsByChanceAsync(context, gameConfiguration, boss, chances).ConfigureAwait(false);
            }
        }
    }

    /// <inheritdoc />
    protected override async ValueTask ApplyAsync(IContext context, GameConfiguration gameConfiguration)
    {
        await BalanceBossesAsync(context, gameConfiguration).ConfigureAwait(false);
    }

    private static async ValueTask ReplaceJewelsAndDropsByChanceAsync(IContext context, GameConfiguration gameConfiguration, MonsterDefinition boss, DropChances chances)
    {
        // The guaranteed ancient and excellent items stay.
        var replacedGroups = boss.DropItemGroups
            .Where(g => g.Description.ToString()!.StartsWith(UpdateSeason2BossStrengthPlugIn.RewardPrefix, StringComparison.Ordinal))
            .Where(g => g.Chance < 1 || g.ItemType == SpecialItemType.RandomItem)
            .ToList();
        foreach (var group in replacedGroups)
        {
            boss.DropItemGroups.Remove(group);
            gameConfiguration.DropItemGroups.Remove(group);
            await context.DeleteAsync(group).ConfigureAwait(false);
        }

        // Coins have no level, so it's the size of the stack.
        AddGroup($"{GuaranteedCoins} lucky coins", 100, i => i is { Group: 14, Number: 100 }).ItemLevel = GuaranteedCoins;

        var fullItems = AddGroup("complete excellent item", chances.FullItem, IsCommonGear);
        fullItems.ItemType = SpecialItemType.Excellent;
        fullItems.ExcellentOptionsAddChance = 1;
        fullItems.ExcellentOptionsMaximumOptionsPerItem = DefaultDropGenerator.ExcellentOptionsOfFullItem;
        AddGroup("talisman of a third wing", chances.ThirdWingTalisman, i => i.Group == WingTalismans.TalismanGroup && WingTalismans.ThirdWings.ContainsKey(i.Number));
        AddGroup("talisman of a second wing", chances.SecondWingTalisman, i => i.Group == WingTalismans.TalismanGroup && WingTalismans.SecondWings.ContainsKey(i.Number));
        AddGroup("custom jewel", chances.CustomJewel, i => CustomJewels.Contains((i.Group, i.Number)));

        // Together, these chances are 100 percent, so there is nothing left for the common drops of the map.
        AddGroup("10 jewels by chance", chances.JewelPack, IsPackedJewel);
        boss.NumberOfMaximumItemDrops = boss.DropItemGroups.Count(g => g.Chance >= 1) + UpdateSeason2BossStrengthPlugIn.DropsByChance;

        DropItemGroup AddGroup(string description, int percentage, Func<ItemDefinition, bool> isPossible)
        {
            var group = context.CreateNew<DropItemGroup>();
            group.Description = UpdateSeason2BossStrengthPlugIn.RewardPrefix + description;
            group.Chance = percentage / 100.0;
            group.ItemType = SpecialItemType.RandomItem;
            group.ItemLevel = 0;
            foreach (var item in gameConfiguration.Items.Where(isPossible))
            {
                group.PossibleItems.Add(item);
            }

            gameConfiguration.DropItemGroups.Add(group);
            boss.DropItemGroups.Add(group);
            return group;
        }
    }

    private static bool IsPackedJewel(ItemDefinition item) => UpdateSeason2BossStrengthPlugIn.PackedJewels.Contains((item.Group, item.Number));

    /// <summary>
    /// Determines whether the item is a weapon or a piece of a set which common monsters drop and which can be excellent.
    /// </summary>
    private static bool IsCommonGear(ItemDefinition item)
        => item.Group <= LastArmorGroup
           && item.Group != ShieldGroup
           && item.IsActive
           && item.DropsFromMonsters
           && item.MaximumSockets == 0
           && item.PossibleItemOptions.Any(o => o.PossibleOptions.Any(p => p.OptionType == ItemOptionTypes.Excellent));

    private static bool IsRewardItem(ItemDefinition item)
        => item.Requirements.Any(r => r.Attribute == Stats.Level && r.MinimumValue >= RewardItemLevel);

    /// <summary>
    /// The chances of the kinds of drops, in percent.
    /// </summary>
    /// <param name="FullItem">The chance of a complete excellent item.</param>
    /// <param name="ThirdWingTalisman">The chance of a talisman of a third wing.</param>
    /// <param name="SecondWingTalisman">The chance of a talisman of a second wing.</param>
    /// <param name="CustomJewel">The chance of a custom jewel.</param>
    internal sealed record DropChances(int FullItem, int ThirdWingTalisman, int SecondWingTalisman, int CustomJewel)
    {
        /// <summary>
        /// Gets the chance of a pack of ten jewels, which is what remains.
        /// </summary>
        public int JewelPack => 100 - this.FullItem - this.ThirdWingTalisman - this.SecondWingTalisman - this.CustomJewel;
    }
}
