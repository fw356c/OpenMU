// <copyright file="CastleHuntFeeCoinType.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.CastleSiege.HuntFee;

/// <summary>
/// The coin types of the entry fee of the Land of Trials.
/// </summary>
/// <remarks>The values are sent to the client; don't change them.</remarks>
public enum CastleHuntFeeCoinType
{
    /// <summary>
    /// The zen of the character, which goes to the tribute of the castle.
    /// </summary>
    Zen = 0,

    /// <summary>
    /// The WCoin (C) of the account.
    /// </summary>
    WCoinC = 1,

    /// <summary>
    /// The WCoin (P) of the account.
    /// </summary>
    WCoinP = 2,

    /// <summary>
    /// The goblin points of the account.
    /// </summary>
    GoblinPoints = 3,
}
