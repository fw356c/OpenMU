// <copyright file="VaultPagesConfiguration.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.VaultPages;

/// <summary>
/// The configuration of the pages of the vault.
/// </summary>
public class VaultPagesConfiguration
{
    /// <summary>
    /// Gets or sets the number of pages of an account without VIP.
    /// </summary>
    public byte FreePageCount { get; set; } = 2;

    /// <summary>
    /// Gets or sets the number of pages of an account with VIP.
    /// </summary>
    public byte VipPageCount { get; set; } = 10;
}
