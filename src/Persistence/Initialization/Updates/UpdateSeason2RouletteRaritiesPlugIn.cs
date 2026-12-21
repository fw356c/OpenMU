// <copyright file="UpdateSeason2RouletteRaritiesPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Updates;

using System.Runtime.InteropServices;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.GameLogic.Roulette;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// Gives the roulette of a Season 2 database the ladder of rarity of <see cref="RouletteConfiguration.CreateDefaultPrizes"/>:
/// one jewel common, its packs of 10, 20 and 30 uncommon, rare and epic, and the custom jewels and talismans of the wings
/// legendary and rarer than every jewel prize. The prizes which still have their former default weights get the new
/// weights and rarities, and the prizes of the packs are added. A prize whose weight is not the former default was
/// changed in the admin panel, and stays as it is.
/// </summary>
[PlugIn]
[Display(Name = nameof(MUnique.OpenMU.Persistence.Initialization.Properties.PlugInResources.UpdateSeason2RouletteRaritiesPlugIn_Name), Description = nameof(MUnique.OpenMU.Persistence.Initialization.Properties.PlugInResources.UpdateSeason2RouletteRaritiesPlugIn_Description), ResourceType = typeof(MUnique.OpenMU.Persistence.Initialization.Properties.PlugInResources))]
[Guid("5F3A9D27-8B61-4E0C-A2D4-9C7E1B5F3A86")]
public class UpdateSeason2RouletteRaritiesPlugIn : UpdatePlugInBase
{
    /// <summary>
    /// The plug-in name.
    /// </summary>
    internal const string PlugInName = "Update Season 2 roulette rarities";

    /// <summary>
    /// The plug-in description.
    /// </summary>
    internal const string PlugInDescription = "This update gives the roulette a ladder of rarity: one jewel is common, its packs of 10, 20 and 30 uncommon, rare and epic, and the custom jewels and talismans of the wings legendary and rarer than every jewel prize.";

    /// <summary>
    /// The weights of the default prizes before this update, by item group and number.
    /// </summary>
    private static readonly Dictionary<(byte Group, short Number), int> FormerWeights = new()
    {
        { (12, 15), 25 },
        { (14, 13), 20 },
        { (14, 14), 20 },
        { (14, 16), 10 },
        { (14, 22), 8 },
        { (14, 31), 6 },
        { (14, 41), 5 },
        { (14, 42), 4 },
        { (14, 44), 2 },
        { (14, 180), 6 },
        { (14, 181), 6 },
        { (14, 182), 6 },
        { (14, 183), 5 },
        { (14, 184), 3 },
        { (14, 185), 2 },
        { (14, 186), 1 },
        { (14, 187), 2 },
        { (13, 83), 2 },
        { (13, 84), 2 },
        { (13, 85), 2 },
        { (13, 88), 1 },
        { (13, 89), 1 },
        { (13, 90), 1 },
        { (13, 92), 1 },
        { (13, 87), 1 },
        { (13, 200), 1 },
        { (13, 201), 1 },
        { (13, 202), 1 },
        { (13, 203), 1 },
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
    public override DateTime CreatedAt => new(2026, 12, 22, 14, 0, 0, DateTimeKind.Utc);

    /// <summary>
    /// Gives the prizes of the stored configuration of the roulette, which still have their former default weights,
    /// the weights and rarities of the default prizes, and adds the default prizes which it does not have.
    /// </summary>
    /// <param name="gameConfiguration">The game configuration.</param>
    internal static void UpdateRarities(GameConfiguration gameConfiguration)
    {
        var plugInConfiguration = gameConfiguration.PlugInConfigurations.FirstOrDefault(c => c.TypeId == typeof(RouletteFeaturePlugIn).GUID);
        if (plugInConfiguration?.GetConfiguration<RouletteConfiguration>(PlainConfigurationReferenceHandler.Instance) is not { } configuration)
        {
            // Without a stored configuration, the roulette uses its default prizes, which have the new weights.
            return;
        }

        var defaults = RouletteConfiguration.CreateDefaultPrizes();
        var changed = false;
        foreach (var prize in configuration.Prizes)
        {
            if (prize.ItemLevel == 0
                && FormerWeights.TryGetValue((prize.ItemGroup, prize.ItemNumber), out var formerWeight) && prize.Weight == formerWeight
                && defaults.FirstOrDefault(d => d.ItemGroup == prize.ItemGroup && d.ItemNumber == prize.ItemNumber && d.ItemLevel == 0) is { } newDefault)
            {
                prize.Weight = newDefault.Weight;
                prize.Rarity = newDefault.Rarity;
                changed = true;
            }
        }

        foreach (var missing in defaults.Where(d => !configuration.Prizes.Any(p => p.ItemGroup == d.ItemGroup && p.ItemNumber == d.ItemNumber && p.ItemLevel == d.ItemLevel)).ToList())
        {
            configuration.Prizes.Add(missing);
            changed = true;
        }

        if (changed)
        {
            plugInConfiguration.SetConfiguration(configuration, PlainConfigurationReferenceHandler.Instance);
        }
    }

    /// <inheritdoc />
    protected override ValueTask ApplyAsync(IContext context, GameConfiguration gameConfiguration)
    {
        UpdateRarities(gameConfiguration);
        return ValueTask.CompletedTask;
    }
}
