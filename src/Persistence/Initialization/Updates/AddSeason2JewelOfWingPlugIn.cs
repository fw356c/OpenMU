// <copyright file="AddSeason2JewelOfWingPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Updates;

using System.Runtime.InteropServices;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// Adds the Jewel of Wing (group 14, number 187), which gives wings of the second and third level and capes their
/// excellent wing options, and its prize of the roulette to a Season 2 database which got the other custom jewels
/// with <see cref="AddSeason2CustomJewelsPlugIn"/> already.
/// </summary>
[PlugIn]
[Display(Name = nameof(MUnique.OpenMU.Persistence.Initialization.Properties.PlugInResources.AddSeason2JewelOfWingPlugIn_Name), Description = nameof(MUnique.OpenMU.Persistence.Initialization.Properties.PlugInResources.AddSeason2JewelOfWingPlugIn_Description), ResourceType = typeof(MUnique.OpenMU.Persistence.Initialization.Properties.PlugInResources))]
[Guid("C3E81B5D-2A47-4F96-B0D8-6E9A1C4F7B23")]
public class AddSeason2JewelOfWingPlugIn : UpdatePlugInBase
{
    /// <summary>
    /// The plug-in name.
    /// </summary>
    internal const string PlugInName = "Add Season 2 Jewel of Wing";

    /// <summary>
    /// The plug-in description.
    /// </summary>
    internal const string PlugInDescription = "This update adds the Jewel of Wing, which gives wings of the second and third level and capes their excellent wing options, and its prize of the roulette.";

    /// <inheritdoc />
    public override string Name => PlugInName;

    /// <inheritdoc />
    public override string Description => PlugInDescription;

    /// <inheritdoc />
    public override string DataInitializationKey => VersionSeason2.DataInitialization.Id;

    /// <inheritdoc />
    public override bool IsMandatory => true;

    /// <inheritdoc />
    public override DateTime CreatedAt => new(2026, 12, 20, 12, 0, 0, DateTimeKind.Utc);

    /// <inheritdoc />
    protected override ValueTask ApplyAsync(IContext context, GameConfiguration gameConfiguration)
    {
        // Both add only what is missing, so the jewels and prizes which exist already stay as they are.
        AddSeason2CustomJewelsPlugIn.AddJewelItems(context, gameConfiguration);
        AddSeason2CustomJewelsPlugIn.AddRoulettePrizes(gameConfiguration);
        return ValueTask.CompletedTask;
    }
}
