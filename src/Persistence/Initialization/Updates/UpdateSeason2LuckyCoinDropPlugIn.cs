// <copyright file="UpdateSeason2LuckyCoinDropPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Updates;

using System.Runtime.InteropServices;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// Lowers the chance of the lucky coin, the coin of the roulette, to drop from a monster from 0.5% to 0.05% in a Season 2
/// database, and lets it drop only from monsters of the level of those of Tarkan (72) and higher; a chance which was changed
/// already stays.
/// </summary>
[PlugIn]
[Display(Name = nameof(MUnique.OpenMU.Persistence.Initialization.Properties.PlugInResources.UpdateSeason2LuckyCoinDropPlugIn_Name), Description = nameof(MUnique.OpenMU.Persistence.Initialization.Properties.PlugInResources.UpdateSeason2LuckyCoinDropPlugIn_Description), ResourceType = typeof(MUnique.OpenMU.Persistence.Initialization.Properties.PlugInResources))]
[Guid("9E5C2A17-3B84-4F61-A0D9-7C2E4B8F1D56")]
public class UpdateSeason2LuckyCoinDropPlugIn : UpdatePlugInBase
{
    /// <summary>
    /// The plug-in name.
    /// </summary>
    internal const string PlugInName = "Update Season 2 lucky coin drop";

    /// <summary>
    /// The plug-in description.
    /// </summary>
    internal const string PlugInDescription = "This update lowers the chance of the lucky coin to drop from a monster from 0.5% to 0.05%, and lets it drop only from monsters of level 72 (Tarkan) and higher.";

    /// <summary>
    /// The chance of the lucky coin to drop from a monster (0.05%).
    /// </summary>
    internal const double DropChance = 0.0005;

    /// <summary>
    /// The lowest level of a monster which drops the lucky coin: the one of the weakest monster of Tarkan, the mutant.
    /// </summary>
    internal const byte MinimumMonsterLevel = 72;

    /// <summary>
    /// The chance which the lucky coin had before.
    /// </summary>
    private const double FormerDropChance = 0.005;

    /// <inheritdoc />
    public override string Name => PlugInName;

    /// <inheritdoc />
    public override string Description => PlugInDescription;

    /// <inheritdoc />
    public override string DataInitializationKey => VersionSeason2.DataInitialization.Id;

    /// <inheritdoc />
    public override bool IsMandatory => true;

    /// <inheritdoc />
    public override DateTime CreatedAt => new(2026, 12, 21, 19, 0, 0, DateTimeKind.Utc);

    /// <inheritdoc />
    protected override ValueTask ApplyAsync(IContext context, GameConfiguration gameConfiguration)
    {
        foreach (var group in gameConfiguration.DropItemGroups.Where(g => g.PossibleItems.Any(i => i is { Group: 14, Number: 100 })))
        {
            if (Math.Abs(group.Chance - FormerDropChance) < 0.00001)
            {
                group.Chance = DropChance;
            }

            if (group.MinimumMonsterLevel is null or <= 1)
            {
                group.MinimumMonsterLevel = MinimumMonsterLevel;
            }
        }

        return ValueTask.CompletedTask;
    }
}
