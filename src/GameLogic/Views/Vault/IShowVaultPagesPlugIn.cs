// <copyright file="IShowVaultPagesPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.Views.Vault;

/// <summary>
/// The view of the pages of the vault, for a client which can switch them, see <see cref="VaultPages.VaultPagesFeaturePlugIn"/>.
/// </summary>
public interface IShowVaultPagesPlugIn : IViewPlugIn
{
    /// <summary>
    /// Shows the opened page of the vault and the number of pages.
    /// </summary>
    /// <param name="page">The number of the opened page, starting at 1.</param>
    /// <param name="pageCount">The number of pages which can be opened.</param>
    /// <param name="usablePageCount">The number of pages on which items can be stored; the pages above only allow to withdraw items.</param>
    ValueTask ShowVaultPagesAsync(byte page, byte pageCount, byte usablePageCount);
}
