// <copyright file="CashShopScriptCategory.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.CashShop;

/// <summary>
/// A category of the client script which the admin panel exports from the cash shop catalog,
/// see <see cref="CashShopSettings.ScriptCategories"/>.
/// </summary>
/// <remarks>
/// The client shows the categories of its script, the server doesn't need them. They're only
/// configured here to export the script.
/// </remarks>
public class CashShopScriptCategory
{
    /// <summary>
    /// Gets or sets the name, which the client shows in the language of the script.
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the sequence numbers of the packages of the category, in the order in which the client shows them.
    /// A package can be in several categories.
    /// </summary>
    public IList<int> PackageSequences { get; set; } = new List<int>();

    /// <inheritdoc />
    public override string ToString() => this.Name;
}
