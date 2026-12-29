// <copyright file="WebsiteRatesReader.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Web.AdminPanel.Operations.Website;

using System.Text.Json;
using System.Text.Json.Serialization;
using MUnique.OpenMU.AttributeSystem;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.DataModel.Configuration.ItemCrafting;
using MUnique.OpenMU.GameLogic.Attributes;
using MUnique.OpenMU.GameLogic.PlayerActions.Craftings;
using MUnique.OpenMU.GameLogic.PlayerActions.ItemConsumeActions;
using MUnique.OpenMU.GameLogic.PlugIns.ChatCommands;
using MUnique.OpenMU.GameLogic.Resets;
using MUnique.OpenMU.GameLogic.VaultPages;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// Reads the <see cref="WebsiteRates"/> out of the game configuration, so that a website always shows the values
/// which the server uses.
/// </summary>
/// <param name="gameConfiguration">The game configuration.</param>
/// <param name="referenceHandler">The reference handler of the configurations of the plug-ins.</param>
internal sealed class WebsiteRatesReader(GameConfiguration gameConfiguration, ReferenceHandler? referenceHandler)
{
    /// <summary>
    /// The group and number of the jewels of bless and soul.
    /// </summary>
    private static readonly (byte Group, short Number)[] BlessAndSoul = [(14, 13), (14, 14)];

    /// <summary>
    /// Reads the rates.
    /// </summary>
    /// <returns>The rates.</returns>
    public WebsiteRates Read()
    {
        var randomItems = gameConfiguration.DropItemGroups.FirstOrDefault(g => g.ItemType == SpecialItemType.RandomItem && g.Monster is null && g.PossibleItems.Count == 0);
        return new WebsiteRates(
            Math.Round(gameConfiguration.ExperienceRate, 2),
            this.GetVipBonus(Stats.BonusExperienceRate),
            randomItems is null ? null : ToPercent(randomItems.Chance),
            this.GetVipBonus(Stats.BonusItemDropRate),
            gameConfiguration.MaximumLevel,
            this.ReadExperienceByResets(),
            this.ReadReset(),
            this.ReadAccountLimits(),
            this.ReadJewels(),
            this.ReadMixes());
    }

    private static double ToPercent(double chance) => Math.Round(chance * 100, 2);

    private static WebsiteJewelRate CreateLevelJewel(string jewel, UpgradeItemLevelConfiguration configuration)
        => new(
            jewel,
            configuration.SuccessRatePercentage,
            configuration.SuccessRateBonusWithLuckPercentage,
            configuration.MaximumLevel + 1,
            configuration.ResetToLevel0WhenFailMinLevel);

    private static WebsiteMixRate CreateMix(ItemCrafting crafting)
    {
        var name = crafting.Name.ToString() ?? string.Empty;
        if (crafting.SimpleCraftingSettings is not { } settings)
        {
            return new WebsiteMixRate(crafting.Number, name, null, 0, 0, 0, 0, 0, 0, 0, 0, 0);
        }

        // Only the combination of the chaos weapons raises its rate by the level of the item.
        var isByItemLevel = crafting.ItemCraftingHandlerClassName == typeof(ChaosWeaponByItemLevelCrafting).FullName;
        return new WebsiteMixRate(
            crafting.Number,
            name,
            settings.SuccessPercent,
            settings.MaximumSuccessPercent > 0 ? settings.MaximumSuccessPercent : 100,
            settings.SuccessPercentageAdditionForLuck,
            settings.SuccessPercentageAdditionForExcellentItem,
            settings.SuccessPercentageAdditionForAncientItem,
            settings.SuccessPercentageAdditionForGuardianItem,
            isByItemLevel ? GetAddPercentage(settings, r => r.MinimumItemLevel > 0) : 0,
            isByItemLevel ? GetAddPercentage(settings, r => r.PossibleItems.Any(i => BlessAndSoul.Contains((i.Group, i.Number)))) : 0,
            settings.Money,
            settings.MoneyPerFinalSuccessPercentage);
    }

    private static int GetAddPercentage(SimpleCraftingSettings settings, Func<ItemCraftingRequiredItem, bool> predicate)
        => settings.RequiredItems.Where(predicate).Select(r => (int)r.AddPercentage).DefaultIfEmpty().Max();

    private double GetVipBonus(AttributeDefinition target)
        => ToPercent(gameConfiguration.CharacterClasses
            .Select(c => c.AttributeCombinations.Where(r => r.InputAttribute == Stats.IsVip && r.TargetAttribute == target).Sum(r => (double)r.InputOperand))
            .DefaultIfEmpty()
            .Max());

    private IReadOnlyList<WebsiteResetExperience> ReadExperienceByResets()
        => this.GetConfiguration<ResetExperiencePlugIn, ResetExperienceConfiguration>()?.Tiers
               .OrderBy(tier => tier.MinimumResets)
               .Select(tier => new WebsiteResetExperience(tier.MinimumResets, tier.MaximumResets, tier.ExperiencePercent))
               .ToList()
           ?? [];

    private WebsiteReset? ReadReset()
    {
        if (this.GetConfiguration<ResetFeaturePlugIn, ResetConfiguration>() is not { } reset)
        {
            return null;
        }

        var points = reset.PointsTiers
            .OrderBy(tier => tier.MinimumResetCount)
            .Select(tier => new WebsiteResetPoints(tier.MinimumResetCount, tier.PointsGranted, tier.VipPointsGranted ?? tier.PointsGranted))
            .ToList();
        if (points.Count == 0)
        {
            points.Add(new WebsiteResetPoints(1, reset.PointsPerReset, reset.PointsPerReset));
        }

        return new WebsiteReset(reset.RequiredLevel, reset.ResetLimit, reset.VipKeepsPosition, points);
    }

    private IReadOnlyList<WebsiteAccountLimit> ReadAccountLimits()
    {
        var limits = new List<WebsiteAccountLimit>();
        if (this.GetConfiguration<OfflineLevelingChatCommandPlugIn, OfflineLevelingConfiguration>() is { } leveling)
        {
            limits.Add(new WebsiteAccountLimit("offlineLevelingHours", leveling.Hours, leveling.VipHours));
        }

        if (this.GetConfiguration<OfflineStoreChatCommandPlugIn, OfflineStoreConfiguration>() is { } store)
        {
            limits.Add(new WebsiteAccountLimit("offlineStoreHours", store.Hours, store.VipHours));
        }

        if (this.GetConfiguration<VaultPagesFeaturePlugIn, VaultPagesConfiguration>() is { } vault)
        {
            limits.Add(new WebsiteAccountLimit("vaultPages", vault.FreePageCount, vault.VipPageCount));
        }

        return limits;
    }

    private IReadOnlyList<WebsiteJewelRate> ReadJewels()
    {
        var jewels = new List<WebsiteJewelRate>();
        if (this.GetConfiguration<BlessJewelConsumeHandlerPlugIn, BlessJewelConsumeHandlerPlugInConfiguration>() is { } bless)
        {
            jewels.Add(CreateLevelJewel("bless", bless));
        }

        if (this.GetConfiguration<SoulJewelConsumeHandlerPlugIn, UpgradeItemLevelConfiguration>() is { } soul)
        {
            jewels.Add(CreateLevelJewel("soul", soul));
        }

        AddOptionJewel<LifeJewelConsumeHandlerPlugIn>("life");
        AddOptionJewel<HarmonyJewelConsumeHandlerPlugIn>("harmony");
        AddOptionJewel<LowerRefineStoneConsumeHandlerPlugIn>("lowerRefineStone");
        AddOptionJewel<HigherRefineStoneConsumeHandlerPlugIn>("higherRefineStone");
        return jewels;

        void AddOptionJewel<TPlugIn>(string jewel)
            where TPlugIn : ItemUpgradeConsumeHandlerPlugIn, new()
        {
            if (this.GetConfiguration<TPlugIn, ItemUpgradeConfiguration>() is { } configuration)
            {
                jewels.Add(new WebsiteJewelRate(jewel, ToPercent(configuration.SuccessChance), 0, null, null));
            }
        }
    }

    private IReadOnlyList<WebsiteMixRate> ReadMixes()
        => gameConfiguration.Monsters
            .Where(npc => npc.IsActive)
            .SelectMany(npc => npc.ItemCraftings)
            .DistinctBy(crafting => crafting.Number)
            .OrderBy(crafting => crafting.Number)
            .Select(CreateMix)
            .ToList();

    /// <summary>
    /// Gets the configuration of a plug-in, or its default, if none is stored.
    /// </summary>
    /// <returns>The configuration; <c>null</c>, if the plug-in is inactive or its stored configuration can't be read.</returns>
    private TConfiguration? GetConfiguration<TPlugIn, TConfiguration>()
        where TPlugIn : ISupportDefaultCustomConfiguration, new()
        where TConfiguration : class
    {
        if (gameConfiguration.PlugInConfigurations.FirstOrDefault(c => c.TypeId == typeof(TPlugIn).GUID) is not { IsActive: true } plugIn)
        {
            return null;
        }

        try
        {
            return plugIn.GetConfiguration<TConfiguration>(referenceHandler) ?? (TConfiguration)new TPlugIn().CreateDefaultConfig();
        }
        catch (JsonException)
        {
            // The website leaves out what can't be read; the server logs the broken configuration itself.
            return null;
        }
    }
}
