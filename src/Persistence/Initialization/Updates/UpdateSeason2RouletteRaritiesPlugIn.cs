// <copyright file="UpdateSeason2RouletteRaritiesPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Updates;

using System.Runtime.InteropServices;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.GameLogic.Roulette;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// Gives the roulette of a Season 2 database the prizes of <see cref="RouletteConfiguration.CreateDefaultPrizes"/>, a
/// ladder of rarity: one jewel common, its packs of 10, 20 and 30 uncommon, rare and epic, and the custom jewels and
/// talismans of the wings legendary and rarer than every jewel prize. The former prizes are replaced, the price,
/// the currency and the other settings of the roulette stay as they are.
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
    internal const string PlugInDescription = "This update replaces the prizes of the roulette by a ladder of rarity: one jewel is common, its packs of 10, 20 and 30 uncommon, rare and epic, and the custom jewels and talismans of the wings legendary and rarer than every jewel prize.";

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
    /// Replaces the prizes of the stored configuration of the roulette by the default prizes.
    /// </summary>
    /// <param name="gameConfiguration">The game configuration.</param>
    internal static void UpdateRarities(GameConfiguration gameConfiguration)
    {
        var plugInConfiguration = gameConfiguration.PlugInConfigurations.FirstOrDefault(c => c.TypeId == typeof(RouletteFeaturePlugIn).GUID);
        if (plugInConfiguration?.GetConfiguration<RouletteConfiguration>(PlainConfigurationReferenceHandler.Instance) is not { } configuration)
        {
            // Without a stored configuration, the roulette uses the default prizes.
            return;
        }

        configuration.Prizes = RouletteConfiguration.CreateDefaultPrizes();
        plugInConfiguration.SetConfiguration(configuration, PlainConfigurationReferenceHandler.Instance);
    }

    /// <inheritdoc />
    protected override ValueTask ApplyAsync(IContext context, GameConfiguration gameConfiguration)
    {
        UpdateRarities(gameConfiguration);
        return ValueTask.CompletedTask;
    }
}
