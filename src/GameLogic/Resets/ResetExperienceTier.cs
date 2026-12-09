// <copyright file="ResetExperienceTier.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.Resets;

/// <summary>
/// A range of resets with its experience rate.
/// </summary>
public class ResetExperienceTier
{
    /// <summary>
    /// Gets or sets the minimum number of resets.
    /// </summary>
    [Display(ResourceType = typeof(PlugInResources), Name = nameof(PlugInResources.ResetExperienceTier_MinimumResets_Name))]
    public int MinimumResets { get; set; }

    /// <summary>
    /// Gets or sets the maximum number of resets; empty for no maximum.
    /// </summary>
    [Display(ResourceType = typeof(PlugInResources), Name = nameof(PlugInResources.ResetExperienceTier_MaximumResets_Name))]
    public int? MaximumResets { get; set; }

    /// <summary>
    /// Gets or sets the experience in percent of the normal experience, e.g. 60.
    /// </summary>
    [Display(ResourceType = typeof(PlugInResources), Name = nameof(PlugInResources.ResetExperienceTier_ExperiencePercent_Name))]
    public double ExperiencePercent { get; set; } = 100;
}
