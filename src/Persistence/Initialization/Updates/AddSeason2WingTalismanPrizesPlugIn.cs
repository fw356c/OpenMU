// <copyright file="AddSeason2WingTalismanPrizesPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Updates;

using System.Runtime.InteropServices;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.GameLogic.Roulette;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// Adds the talismans of the wings (<see cref="AddSeason2WingTalismansPlugIn"/>) to the prizes of the roulette of a
/// Season 2 database.
/// </summary>
[PlugIn]
[Display(Name = nameof(MUnique.OpenMU.Persistence.Initialization.Properties.PlugInResources.AddSeason2WingTalismanPrizesPlugIn_Name), Description = nameof(MUnique.OpenMU.Persistence.Initialization.Properties.PlugInResources.AddSeason2WingTalismanPrizesPlugIn_Description), ResourceType = typeof(MUnique.OpenMU.Persistence.Initialization.Properties.PlugInResources))]
[Guid("8D2F6B34-1C5E-4A97-B3E0-7F4A9C2D6E18")]
public class AddSeason2WingTalismanPrizesPlugIn : UpdatePlugInBase
{
    /// <summary>
    /// The plug-in name.
    /// </summary>
    internal const string PlugInName = "Add Season 2 wing talisman prizes";

    /// <summary>
    /// The plug-in description.
    /// </summary>
    internal const string PlugInDescription = "This update adds the talismans of the wings to the prizes of the roulette: those of the first wings are rare, those of the second wings epic and those of the third wings and the cape of emperor legendary.";

    /// <inheritdoc />
    public override string Name => PlugInName;

    /// <inheritdoc />
    public override string Description => PlugInDescription;

    /// <inheritdoc />
    public override string DataInitializationKey => VersionSeason2.DataInitialization.Id;

    /// <inheritdoc />
    public override bool IsMandatory => true;

    /// <inheritdoc />
    public override DateTime CreatedAt => new(2026, 12, 22, 13, 0, 0, DateTimeKind.Utc);

    /// <inheritdoc />
    protected override ValueTask ApplyAsync(IContext context, GameConfiguration gameConfiguration)
    {
        // The talismans come first, in case this update runs before theirs; both add only what is missing.
        AddSeason2WingTalismansPlugIn.AddTalismans(context, gameConfiguration);
        AddSeason2CustomJewelsPlugIn.AddRoulettePrizes(gameConfiguration, RouletteConfiguration.CreateWingTalismanPrizes());
        return ValueTask.CompletedTask;
    }
}
