// <copyright file="CashShopScriptDescription.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.CashShop;

/// <summary>
/// The description of a package in the client script which the admin panel exports from the cash shop catalog,
/// see <see cref="CashShopSettings.ScriptDescriptions"/>.
/// </summary>
public class CashShopScriptDescription
{
    /// <summary>
    /// Gets or sets the sequence number of the package.
    /// </summary>
    public int PackageSequence { get; set; }

    /// <summary>
    /// Gets or sets the text, which the client shows in the language of the script. A '#' starts a new line.
    /// </summary>
    public string Text { get; set; } = string.Empty;

    /// <inheritdoc />
    public override string ToString() => $"{this.PackageSequence}: {this.Text}";
}
