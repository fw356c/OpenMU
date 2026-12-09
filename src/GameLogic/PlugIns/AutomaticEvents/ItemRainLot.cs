// <copyright file="ItemRainLot.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlugIns.AutomaticEvents;

using MUnique.OpenMU.GameLogic.Rewards;

/// <summary>
/// A lot of the item rain: some copies of an item, which drop some seconds after the start.
/// </summary>
public class ItemRainLot : RewardItem
{
    /// <summary>
    /// Gets or sets the seconds after the start at which the lot drops.
    /// </summary>
    [Display(ResourceType = typeof(PlugInResources), Name = nameof(PlugInResources.ItemRainLot_DelaySeconds_Name))]
    public int DelaySeconds { get; set; }
}
