// <copyright file="ResetExperienceConfiguration.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.Resets;

/// <summary>
/// The configuration of the <see cref="ResetExperiencePlugIn"/>.
/// </summary>
public class ResetExperienceConfiguration
{
    /// <summary>
    /// Gets or sets the tiers; the first one which contains the resets of a player applies.
    /// </summary>
    [Display(ResourceType = typeof(PlugInResources), Name = nameof(PlugInResources.ResetExperienceConfiguration_Tiers_Name))]
    public IList<ResetExperienceTier> Tiers { get; set; } = new List<ResetExperienceTier>();

    /// <summary>
    /// Creates the default configuration: 100 % up to 50 resets, 60 % from 51 to 150 resets and 40 % above.
    /// </summary>
    /// <returns>The default configuration.</returns>
    public static ResetExperienceConfiguration CreateDefault() => new()
    {
        Tiers =
        [
            new() { MinimumResets = 0, MaximumResets = 50, ExperiencePercent = 100 },
            new() { MinimumResets = 51, MaximumResets = 150, ExperiencePercent = 60 },
            new() { MinimumResets = 151, ExperiencePercent = 40 },
        ],
    };
}
