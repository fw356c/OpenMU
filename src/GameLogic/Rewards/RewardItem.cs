// <copyright file="RewardItem.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.Rewards;

/// <summary>
/// An item which a player gets as reward, e.g. of the daily reward, the quiz or an event.
/// </summary>
public class RewardItem
{
    /// <summary>
    /// Gets or sets the group of the item.
    /// </summary>
    [Display(ResourceType = typeof(PlugInResources), Name = nameof(PlugInResources.RewardItem_ItemGroup_Name))]
    public byte ItemGroup { get; set; }

    /// <summary>
    /// Gets or sets the number of the item in its group.
    /// </summary>
    [Display(ResourceType = typeof(PlugInResources), Name = nameof(PlugInResources.RewardItem_ItemNumber_Name))]
    public short ItemNumber { get; set; }

    /// <summary>
    /// Gets or sets the level of the item.
    /// </summary>
    [Display(ResourceType = typeof(PlugInResources), Name = nameof(PlugInResources.RewardItem_Level_Name))]
    public byte Level { get; set; }

    /// <summary>
    /// Gets or sets the number of items; stackable items are given as one stack.
    /// </summary>
    [Display(ResourceType = typeof(PlugInResources), Name = nameof(PlugInResources.RewardItem_Count_Name))]
    public byte Count { get; set; } = 1;

    /// <summary>
    /// Gets or sets the weight, when one of several rewards is drawn; a higher weight is drawn more often.
    /// </summary>
    [Display(ResourceType = typeof(PlugInResources), Name = nameof(PlugInResources.RewardItem_Weight_Name))]
    public int Weight { get; set; } = 1;

    /// <inheritdoc />
    public override string ToString() => $"{this.ItemGroup}/{this.ItemNumber} +{this.Level} x{this.Count}";
}
