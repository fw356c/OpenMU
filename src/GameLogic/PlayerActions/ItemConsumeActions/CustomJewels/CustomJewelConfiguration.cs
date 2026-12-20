// <copyright file="CustomJewelConfiguration.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlayerActions.ItemConsumeActions.CustomJewels;

using MUnique.OpenMU.GameLogic.Properties;

/// <summary>
/// The configuration of a custom jewel (<see cref="CustomJewelConsumeHandlerPlugInBase"/>).
/// </summary>
public class CustomJewelConfiguration
{
    /// <summary>
    /// Gets or sets the chance in percent that the jewel improves the item. When it fails, the jewel is used up
    /// and the item stays as it was.
    /// </summary>
    [Display(Name = nameof(PlugInResources.CustomJewelConfiguration_SuccessRatePercentage_Caption), ResourceType = typeof(PlugInResources))]
    public byte SuccessRatePercentage { get; set; } = 100;

    /// <summary>
    /// Gets or sets the highest item level, which the jewels of level and full raise items to.
    /// </summary>
    [Display(Name = nameof(PlugInResources.CustomJewelConfiguration_MaximumItemLevel_Caption), ResourceType = typeof(PlugInResources))]
    public byte MaximumItemLevel { get; set; } = 15;

    /// <summary>
    /// Gets or sets the highest number of excellent options, which the jewels of excellent and full give items.
    /// </summary>
    [Display(Name = nameof(PlugInResources.CustomJewelConfiguration_MaximumExcellentOptions_Caption), ResourceType = typeof(PlugInResources))]
    public byte MaximumExcellentOptions { get; set; } = 6;

    /// <summary>
    /// Gets or sets a value indicating whether the jewel can be used on weapons and shields.
    /// </summary>
    [Display(Name = nameof(PlugInResources.CustomJewelConfiguration_OnWeapons_Caption), ResourceType = typeof(PlugInResources))]
    public bool OnWeapons { get; set; } = true;

    /// <summary>
    /// Gets or sets a value indicating whether the jewel can be used on armors (helms, armors, pants, gloves, boots).
    /// </summary>
    [Display(Name = nameof(PlugInResources.CustomJewelConfiguration_OnArmors_Caption), ResourceType = typeof(PlugInResources))]
    public bool OnArmors { get; set; } = true;

    /// <summary>
    /// Gets or sets a value indicating whether the jewel can be used on wings.
    /// </summary>
    [Display(Name = nameof(PlugInResources.CustomJewelConfiguration_OnWings_Caption), ResourceType = typeof(PlugInResources))]
    public bool OnWings { get; set; } = true;

    /// <summary>
    /// Gets or sets a value indicating whether the jewels of additional and full give a wing which has no additional
    /// option yet always the recovery of health, if the wing can have it, instead of a random one of its options.
    /// </summary>
    [Display(Name = nameof(PlugInResources.CustomJewelConfiguration_HealthRecoveryOnWings_Caption), ResourceType = typeof(PlugInResources))]
    public bool HealthRecoveryOnWings { get; set; } = true;
}
