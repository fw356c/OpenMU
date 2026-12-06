// <copyright file="ChaosWeaponByItemLevelCrafting.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlayerActions.Craftings;

using MUnique.OpenMU.DataModel.Configuration.ItemCrafting;
using MUnique.OpenMU.DataModel.Configuration.Items;
using MUnique.OpenMU.GameLogic.PlayerActions.Items;
using MUnique.OpenMU.GameLogic.Views.NPC;

/// <summary>
/// The chaos weapon crafting, whose success rate depends on the level of the items instead of their price.
/// </summary>
/// <remarks>
/// The success rate is calculated with the values of the <see cref="SimpleCraftingSettings"/>:
/// <list type="bullet">
///   <item><see cref="SimpleCraftingSettings.SuccessPercent"/> is the rate of an item of the minimum level.</item>
///   <item>For each item of a required item with a <see cref="ItemCraftingRequiredItem.MinimumItemLevel"/>, the rate rises by
///     its <see cref="ItemCraftingRequiredItem.AddPercentage"/> for each level above that minimum level, and by
///     <see cref="SimpleCraftingSettings.SuccessPercentageAdditionForLuck"/> if it has luck.</item>
///   <item>For the other required items, like jewels, the rate rises by their <see cref="ItemCraftingRequiredItem.AddPercentage"/>
///     for each item above the minimum amount.</item>
///   <item>The rate is limited by <see cref="SimpleCraftingSettings.MaximumSuccessPercent"/>, if set, and by 100 %.</item>
/// </list>
/// </remarks>
public class ChaosWeaponByItemLevelCrafting : ChaosWeaponAndFirstWingsCrafting
{
    private readonly SimpleCraftingSettings _settings;

    /// <summary>
    /// Initializes a new instance of the <see cref="ChaosWeaponByItemLevelCrafting"/> class.
    /// </summary>
    /// <param name="settings">The settings.</param>
    public ChaosWeaponByItemLevelCrafting(SimpleCraftingSettings settings)
        : base(settings)
    {
        this._settings = settings;
    }

    /// <inheritdoc />
    public override CraftingResult? TryGetRequiredItems(Player player, out IList<CraftingRequiredItemLink> items, out byte successRateByItems)
    {
        var result = base.TryGetRequiredItems(player, out items, out successRateByItems);
        if (result is not null)
        {
            return result;
        }

        int rate = this._settings.SuccessPercent;
        foreach (var link in items)
        {
            var requirement = link.ItemRequirement;
            if (requirement.MinimumItemLevel > 0)
            {
                foreach (var item in link.Items)
                {
                    rate += Math.Max(0, item.Level - requirement.MinimumItemLevel) * requirement.AddPercentage;
                    if (item.ItemOptions.Any(o => o.ItemOption?.OptionType == ItemOptionTypes.Luck))
                    {
                        rate += this._settings.SuccessPercentageAdditionForLuck;
                    }
                }
            }
            else
            {
                var count = link.Items.Sum(i => i.IsStackable() ? i.Durability : 1);
                rate += (int)Math.Max(0, count - requirement.MinimumAmount) * requirement.AddPercentage;
            }
        }

        if (this._settings.MaximumSuccessPercent > 0)
        {
            rate = Math.Min(this._settings.MaximumSuccessPercent, rate);
        }

        successRateByItems = (byte)Math.Clamp(rate, 0, 100);
        return default;
    }
}
