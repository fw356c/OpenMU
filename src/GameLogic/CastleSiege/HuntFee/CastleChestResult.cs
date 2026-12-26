// <copyright file="CastleChestResult.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.CastleSiege.HuntFee;

/// <summary>
/// The result of taking an item or coins out of the castle chest.
/// </summary>
/// <remarks>The values are sent to the client; don't change them.</remarks>
public enum CastleChestResult
{
    /// <summary>
    /// The item or the coins were taken.
    /// </summary>
    Success = 0,

    /// <summary>
    /// The player isn't the guild master of the castle owner.
    /// </summary>
    NotOwnerGuildMaster = 1,

    /// <summary>
    /// The inventory has no space for the item.
    /// </summary>
    InventoryFull = 2,

    /// <summary>
    /// The slot is empty, or the amount is invalid.
    /// </summary>
    Invalid = 3,

    /// <summary>
    /// It failed for another reason, e.g. the castle chest couldn't be saved.
    /// </summary>
    Failed = 4,
}
