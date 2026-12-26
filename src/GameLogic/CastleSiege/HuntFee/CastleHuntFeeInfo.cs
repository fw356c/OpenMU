// <copyright file="CastleHuntFeeInfo.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.CastleSiege.HuntFee;

/// <summary>
/// The entry fee of the Land of Trials as the window of its guard shows it to a player.
/// </summary>
/// <param name="IsOwnerGuildMaster">If set to <c>true</c>, the player is the guild master of the castle owner and may change the fee.</param>
/// <param name="IsExempt">If set to <c>true</c>, the player belongs to the guild or alliance of the castle owner and enters for free.</param>
/// <param name="IsOpenToOthers">If set to <c>true</c>, players outside of the guild and alliance of the castle owner may enter.</param>
/// <param name="FeeVersion">The version of the fee.</param>
/// <param name="Fee">The fee.</param>
/// <param name="Configuration">The configuration with the limits.</param>
public sealed record CastleHuntFeeInfo(
    bool IsOwnerGuildMaster,
    bool IsExempt,
    bool IsOpenToOthers,
    int FeeVersion,
    CastleHuntFee Fee,
    CastleHuntFeeConfiguration Configuration);
