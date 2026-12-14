// <copyright file="AccountVaultPage.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.DataModel.Entities;

/// <summary>
/// An additional page of the vault of an account. The first page is <see cref="Account.Vault"/>.
/// </summary>
public class AccountVaultPage
{
    /// <summary>
    /// Gets or sets the number of the page, starting at 2 for the first additional page.
    /// </summary>
    public byte Number { get; set; }

    /// <summary>
    /// Gets or sets the items of the page.
    /// </summary>
    [MemberOfAggregate]
    public virtual ItemStorage? Storage { get; set; }

    /// <inheritdoc />
    public override string ToString()
    {
        return $"Vault page {this.Number}";
    }
}
