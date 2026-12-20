// <copyright file="UpdateSeason2WingMixesPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Updates;

using System.Runtime.InteropServices;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.DataModel.Configuration.ItemCrafting;
using MUnique.OpenMU.DataModel.Configuration.Items;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// Removes the wings of the classes which season 2 doesn't have from the mixes of the chaos machine of a Season 2
/// database: the wings of the summoner (Wings of Curse, Wings of Despair, Wing of Dimension) and the capes of the
/// rage fighter (Cape of Fighter, Cape of Overrule). The mixes don't create them anymore and don't take them as
/// ingredients. The wings of the other classes stay, the third wings included.
/// </summary>
[PlugIn]
[Display(Name = nameof(MUnique.OpenMU.Persistence.Initialization.Properties.PlugInResources.UpdateSeason2WingMixesPlugIn_Name), Description = nameof(MUnique.OpenMU.Persistence.Initialization.Properties.PlugInResources.UpdateSeason2WingMixesPlugIn_Description), ResourceType = typeof(MUnique.OpenMU.Persistence.Initialization.Properties.PlugInResources))]
[Guid("8D4F2B19-6C3A-4E70-9A5D-2B7E1F0C6A84")]
public class UpdateSeason2WingMixesPlugIn : UpdatePlugInBase
{
    /// <summary>
    /// The plug-in name.
    /// </summary>
    internal const string PlugInName = "Update Season 2 wing mixes";

    /// <summary>
    /// The plug-in description.
    /// </summary>
    internal const string PlugInDescription = "This update removes the wings of the summoner and the capes of the rage fighter, classes which season 2 doesn't have, from the mixes of the chaos machine.";

    /// <summary>
    /// The item group of the wings.
    /// </summary>
    private const byte WingGroup = 12;

    /// <summary>
    /// The numbers of the wings of the classes which season 2 doesn't have.
    /// </summary>
    private static readonly short[] NonSeason2WingNumbers =
    [
        41, // Wings of Curse
        42, // Wings of Despair
        43, // Wing of Dimension
        49, // Cape of Fighter
        50, // Cape of Overrule
    ];

    /// <inheritdoc />
    public override string Name => PlugInName;

    /// <inheritdoc />
    public override string Description => PlugInDescription;

    /// <inheritdoc />
    public override string DataInitializationKey => VersionSeason2.DataInitialization.Id;

    /// <inheritdoc />
    public override bool IsMandatory => true;

    /// <inheritdoc />
    public override DateTime CreatedAt => new(2026, 12, 20, 13, 0, 0, DateTimeKind.Utc);

    /// <summary>
    /// Removes the wings of the classes which season 2 doesn't have from the results and ingredients of all mixes.
    /// </summary>
    /// <param name="context">The persistence context.</param>
    /// <param name="gameConfiguration">The game configuration.</param>
    /// <returns>The task.</returns>
    internal static async ValueTask RemoveNonSeason2WingsAsync(IContext context, GameConfiguration gameConfiguration)
    {
        var settings = gameConfiguration.Monsters
            .SelectMany(m => m.ItemCraftings)
            .Select(c => c.SimpleCraftingSettings)
            .OfType<SimpleCraftingSettings>()
            .ToList();
        foreach (var setting in settings)
        {
            foreach (var result in setting.ResultItems.Where(r => IsNonSeason2Wing(r.ItemDefinition)).ToList())
            {
                setting.ResultItems.Remove(result);
                await context.DeleteAsync(result).ConfigureAwait(false);
            }

            foreach (var required in setting.RequiredItems)
            {
                foreach (var item in required.PossibleItems.Where(IsNonSeason2Wing).ToList())
                {
                    required.PossibleItems.Remove(item);
                }
            }
        }
    }

    /// <inheritdoc />
    protected override async ValueTask ApplyAsync(IContext context, GameConfiguration gameConfiguration)
    {
        await RemoveNonSeason2WingsAsync(context, gameConfiguration).ConfigureAwait(false);
    }

    private static bool IsNonSeason2Wing(ItemDefinition? item)
        => item is { Group: WingGroup } && NonSeason2WingNumbers.Contains(item.Number);
}
