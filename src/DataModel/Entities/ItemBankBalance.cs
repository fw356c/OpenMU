// <copyright file="ItemBankBalance.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.DataModel.Entities;

/// <summary>
/// The number of items of one kind which an account keeps in the item bank.
/// </summary>
/// <remarks>
/// The kind of item is identified by its group, number and level, like the entries of the
/// configuration of the item bank, so that a balance stays valid when the configuration changes.
/// </remarks>
public class ItemBankBalance
{
    /// <summary>
    /// Gets or sets the group of the item.
    /// </summary>
    public byte ItemGroup { get; set; }

    /// <summary>
    /// Gets or sets the number of the item.
    /// </summary>
    public short ItemNumber { get; set; }

    /// <summary>
    /// Gets or sets the level of the item.
    /// </summary>
    public byte ItemLevel { get; set; }

    /// <summary>
    /// Gets or sets the number of items in the bank.
    /// </summary>
    public int Count { get; set; }

    /// <inheritdoc />
    public override string ToString()
    {
        return $"{this.ItemGroup}/{this.ItemNumber} +{this.ItemLevel}: {this.Count}";
    }
}
