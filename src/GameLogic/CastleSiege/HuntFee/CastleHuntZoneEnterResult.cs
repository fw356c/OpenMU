// <copyright file="CastleHuntZoneEnterResult.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.CastleSiege.HuntFee;

/// <summary>
/// The result of entering the Land of Trials.
/// </summary>
/// <remarks>The values are sent to the client; don't change them.</remarks>
public enum CastleHuntZoneEnterResult
{
    /// <summary>
    /// The fee was paid and the player is warped.
    /// </summary>
    Success = 0,

    /// <summary>
    /// The Land of Trials is closed to players outside of the guild and alliance of the castle owner.
    /// </summary>
    Closed = 1,

    /// <summary>
    /// The player doesn't have enough zen.
    /// </summary>
    NotEnoughZen = 2,

    /// <summary>
    /// The account of the player doesn't have enough coins.
    /// </summary>
    NotEnoughCoins = 3,

    /// <summary>
    /// The player doesn't have the items of the fee.
    /// </summary>
    MissingItems = 4,

    /// <summary>
    /// The fee changed since the client showed it.
    /// </summary>
    FeeChanged = 5,

    /// <summary>
    /// Another reason, e.g. the castle chest is full.
    /// </summary>
    Other = 6,
}
