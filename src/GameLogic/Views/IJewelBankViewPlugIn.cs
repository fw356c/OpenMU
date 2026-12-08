// <copyright file="IJewelBankViewPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.Views;

using MUnique.OpenMU.GameLogic.JewelBank;

/// <summary>
/// Interface of a view whose implementation informs about the jewel bank of the account.
/// </summary>
public interface IJewelBankViewPlugIn : IViewPlugIn
{
    /// <summary>
    /// Shows the jewel bank with the balances of the account.
    /// </summary>
    /// <param name="balances">The jewels with their balance.</param>
    ValueTask ShowBalancesAsync(IReadOnlyList<(JewelBankJewel Jewel, int Amount)> balances);
}
