// <copyright file="WingOptionCounts.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.VersionSeasonSix;

using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.DataModel.Configuration.ItemCrafting;
using MUnique.OpenMU.DataModel.Configuration.Items;
using MUnique.OpenMU.Interfaces;
using MUnique.OpenMU.Persistence.Initialization.Properties;
using MUnique.OpenMU.Persistence.Initialization.VersionSeasonSix.Items;

/// <summary>
/// Adds the tables which decide how many "excellent" wing options the wings and capes of the second and third level get
/// from the chaos machine.
/// </summary>
/// <remarks>
/// By default a wing gets one option, like in the original game. The tables also contain the higher numbers with a
/// weight of 0, up to all options of the wing, so that a server owner only has to raise their weights.
/// </remarks>
internal static class WingOptionCounts
{
    /// <summary>
    /// The number of the crafting of the wings of the second level.
    /// </summary>
    internal const byte SecondWingsCraftingNumber = 7;

    /// <summary>
    /// The number of the crafting of the first capes.
    /// </summary>
    internal const byte CapeCraftingNumber = 24;

    /// <summary>
    /// The number of the crafting of the wings of the third level (its second stage).
    /// </summary>
    internal const byte ThirdWingsCraftingNumber = 39;

    /// <summary>
    /// The chance that a wing of the third level gets wing options, in percent.
    /// </summary>
    internal const byte ThirdWingsOptionChance = 5;

    private const short SecondWingsTableNumber = 4;

    private const short CapeTableNumber = 5;

    private const short ThirdWingsTableNumber = 6;

    /// <summary>
    /// The weights of the options of the third wings, by their number: ignore defense, reflect damage, recover health
    /// and recover mana.
    /// </summary>
    private static readonly Dictionary<int, byte> ThirdWingOptionWeights = new() { { 1, 4 }, { 2, 2 }, { 3, 7 }, { 4, 7 } };

    /// <summary>
    /// Adds the tables to the craftings of the chaos machine which don't have one yet. Craftings which already have a
    /// table are not changed.
    /// </summary>
    /// <param name="context">The context.</param>
    /// <param name="gameConfiguration">The game configuration.</param>
    internal static void AddIfMissing(IContext context, GameConfiguration gameConfiguration)
    {
        foreach (var settings in GetSettingsWithoutTable(gameConfiguration, SecondWingsCraftingNumber))
        {
            settings.ResultItemExcellentOptionCountTable = WeightedValueTableFactory.GetOrCreate(
                context,
                gameConfiguration,
                SecondWingsTableNumber,
                LocalizedString.FromResource(() => WeightedValueTableNames.SecondWingsOptionCount),
                LocalizedString.FromResource(() => WeightedValueTableNames.SecondWingsOptionCountDescription),
                [(1, 100), (2, 0), (3, 0)]);
        }

        foreach (var settings in GetSettingsWithoutTable(gameConfiguration, CapeCraftingNumber))
        {
            settings.ResultItemExcellentOptionCountTable = WeightedValueTableFactory.GetOrCreate(
                context,
                gameConfiguration,
                CapeTableNumber,
                LocalizedString.FromResource(() => WeightedValueTableNames.CapeOptionCount),
                LocalizedString.FromResource(() => WeightedValueTableNames.CapeOptionCountDescription),
                [(1, 100), (2, 0), (3, 0), (4, 0)]);
        }

        foreach (var settings in GetSettingsWithoutTable(gameConfiguration, ThirdWingsCraftingNumber))
        {
            settings.ResultItemExcellentOptionCountTable = WeightedValueTableFactory.GetOrCreate(
                context,
                gameConfiguration,
                ThirdWingsTableNumber,
                LocalizedString.FromResource(() => WeightedValueTableNames.ThirdWingsOptionCount),
                LocalizedString.FromResource(() => WeightedValueTableNames.ThirdWingsOptionCountDescription),
                [(1, 100), (2, 0), (3, 0), (4, 0)]);

            // The crafting had a fixed chance and fixed weights before, and ignored the values of the configuration.
            settings.ResultItemExcellentOptionChance = ThirdWingsOptionChance;
            SetThirdWingOptionWeights(settings);
        }
    }

    private static List<SimpleCraftingSettings> GetSettingsWithoutTable(GameConfiguration gameConfiguration, byte craftingNumber)
    {
        return gameConfiguration.Monsters
            .Where(monster => monster.NpcWindow == NpcWindow.ChaosMachine)
            .SelectMany(monster => monster.ItemCraftings)
            .Where(crafting => crafting.Number == craftingNumber)
            .Select(crafting => crafting.SimpleCraftingSettings)
            .OfType<SimpleCraftingSettings>()
            .Where(settings => settings.ResultItemExcellentOptionCountTable is null)
            .ToList();
    }

    private static void SetThirdWingOptionWeights(SimpleCraftingSettings settings)
    {
        var options = settings.ResultItems
            .SelectMany(result => result.ItemDefinition?.PossibleItemOptions ?? [])
            .Distinct()
            .SelectMany(definition => definition.PossibleOptions)
            .Where(option => option.OptionType == ItemOptionTypes.Wing);
        foreach (var option in options)
        {
            if (ThirdWingOptionWeights.TryGetValue(option.Number, out var weight))
            {
                option.Weight = weight;
            }
        }
    }
}
