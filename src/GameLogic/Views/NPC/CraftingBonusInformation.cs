// <copyright file="CraftingBonusInformation.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.Views.NPC;

using MUnique.OpenMU.GameLogic.Attributes;

/// <summary>
/// The bonuses in percentage points which are added to the success rate of the craftings of a player.
/// </summary>
/// <param name="CastleBonus">The bonus of the alliance which owns the castle.</param>
/// <param name="CrywolfBonus">The bonus of the crywolf fortress; negative while its penalty applies.</param>
/// <param name="TotalBonus">
/// The bonus which is applied to the success rate, the truncated <see cref="Stats.CraftingBonusPercentage"/>.
/// It's usually the sum of the others.
/// </param>
public readonly record struct CraftingBonusInformation(int CastleBonus, int CrywolfBonus, int TotalBonus);
