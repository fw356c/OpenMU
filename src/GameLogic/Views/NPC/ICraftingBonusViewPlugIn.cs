// <copyright file="ICraftingBonusViewPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.Views.NPC;

/// <summary>
/// Shows the crafting bonuses of the player to a client which calculates the success rate of the craftings by itself,
/// so that it can show them next to it.
/// </summary>
public interface ICraftingBonusViewPlugIn : IViewPlugIn
{
    /// <summary>
    /// Shows the crafting bonuses of the player.
    /// </summary>
    /// <param name="bonus">The bonuses.</param>
    ValueTask ShowCraftingBonusAsync(CraftingBonusInformation bonus);
}
