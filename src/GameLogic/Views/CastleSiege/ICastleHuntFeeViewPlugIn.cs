// <copyright file="ICastleHuntFeeViewPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.Views.CastleSiege;

using MUnique.OpenMU.GameLogic.CastleSiege.HuntFee;

/// <summary>
/// Shows the entry fee of the Land of Trials and the castle chest to a client which has windows for them.
/// </summary>
public interface ICastleHuntFeeViewPlugIn : IViewPlugIn
{
    /// <summary>
    /// Shows the entry fee of the Land of Trials.
    /// </summary>
    /// <param name="info">The fee and its limits.</param>
    ValueTask ShowHuntFeeInfoAsync(CastleHuntFeeInfo info);

    /// <summary>
    /// Shows the result of setting the entry fee.
    /// </summary>
    /// <param name="result">The result.</param>
    ValueTask ShowHuntFeeSetResultAsync(CastleHuntFeeSetResult result);

    /// <summary>
    /// Shows the result of entering the Land of Trials.
    /// </summary>
    /// <param name="result">The result.</param>
    ValueTask ShowHuntZoneEnterResultAsync(CastleHuntZoneEnterResult result);

    /// <summary>
    /// Shows the content of the castle chest.
    /// </summary>
    /// <param name="isOwnerGuildMaster">If set to <c>true</c>, the player may take items and coins.</param>
    /// <param name="wcoinC">The WCoin (C) of the coin vault.</param>
    /// <param name="wcoinP">The WCoin (P) of the coin vault.</param>
    /// <param name="goblinPoints">The goblin points of the coin vault.</param>
    /// <param name="items">The items of the chest.</param>
    ValueTask ShowCastleChestAsync(bool isOwnerGuildMaster, long wcoinC, long wcoinP, long goblinPoints, IReadOnlyCollection<Item> items);

    /// <summary>
    /// Shows the result of taking an item or coins out of the castle chest.
    /// </summary>
    /// <param name="result">The result.</param>
    ValueTask ShowCastleChestResultAsync(CastleChestResult result);
}
