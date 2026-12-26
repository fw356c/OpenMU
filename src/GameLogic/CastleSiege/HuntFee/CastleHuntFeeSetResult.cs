// <copyright file="CastleHuntFeeSetResult.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.CastleSiege.HuntFee;

/// <summary>
/// The result of setting the entry fee of the Land of Trials.
/// </summary>
/// <remarks>The values are sent to the client; don't change them.</remarks>
public enum CastleHuntFeeSetResult
{
    /// <summary>
    /// The fee was set.
    /// </summary>
    Success = 0,

    /// <summary>
    /// The player isn't the guild master of the castle owner.
    /// </summary>
    NotOwnerGuildMaster = 1,

    /// <summary>
    /// The fee is invalid or over a limit of the configuration.
    /// </summary>
    Invalid = 2,

    /// <summary>
    /// An item of the fee may not be asked for.
    /// </summary>
    ItemNotAllowed = 3,

    /// <summary>
    /// The feature is disabled.
    /// </summary>
    Disabled = 4,
}
