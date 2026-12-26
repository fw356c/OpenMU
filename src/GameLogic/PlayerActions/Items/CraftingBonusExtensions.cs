// <copyright file="CraftingBonusExtensions.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlayerActions.Items;

using MUnique.OpenMU.GameLogic.Attributes;
using MUnique.OpenMU.GameLogic.CastleSiege;
using MUnique.OpenMU.GameLogic.Crywolf;
using MUnique.OpenMU.GameLogic.Views.NPC;

/// <summary>
/// Extensions to get and show the crafting bonuses of a player, which are added to the success rate of its craftings
/// by <see cref="BaseItemCraftingHandler.ApplyCraftingBonus"/>.
/// </summary>
public static class CraftingBonusExtensions
{
    /// <summary>
    /// Gets the crafting bonuses of the player, by their sources.
    /// </summary>
    /// <param name="player">The player.</param>
    /// <returns>The crafting bonuses of the player.</returns>
    public static CraftingBonusInformation GetCraftingBonus(this Player player)
    {
        var plugIns = player.GameContext.FeaturePlugIns;
        var castleBonus = plugIns.GetPlugIn<CastleSiegeOwnerBenefitPlugIn>()?.GetCraftingBonus(player) ?? 0;
        var crywolfBonus = plugIns.GetPlugIn<CrywolfPlugIn>()?.GetCraftingBonus(player) ?? 0;

        // The same truncation as when the bonus is applied, so the client shows the success rate which is used.
        var totalBonus = (int)(player.Attributes?[Stats.CraftingBonusPercentage] ?? 0);
        return new CraftingBonusInformation(castleBonus, crywolfBonus, totalBonus);
    }

    /// <summary>
    /// Shows the crafting bonuses of the player to its client.
    /// </summary>
    /// <param name="player">The player.</param>
    public static ValueTask ShowCraftingBonusAsync(this Player player)
    {
        return player.InvokeViewPlugInAsync<ICraftingBonusViewPlugIn>(p => p.ShowCraftingBonusAsync(player.GetCraftingBonus()));
    }
}
