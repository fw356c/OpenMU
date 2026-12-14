// <copyright file="VaultPagesFeaturePlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.VaultPages;

using System.Runtime.InteropServices;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// The pages of the vault: an account has several vaults, which the client switches with the arrows of its vault
/// window. Accounts without VIP have fewer pages than accounts with VIP; the pages above the number of the account
/// keep their items, which can only be withdrawn.
/// </summary>
[PlugIn]
[Display(Name = nameof(PlugInResources.VaultPagesFeaturePlugIn_Name), Description = nameof(PlugInResources.VaultPagesFeaturePlugIn_Description), ResourceType = typeof(PlugInResources))]
[Guid("6E2B8F41-3C9D-4A75-B1E6-8D0F2C5A7B39")]
public class VaultPagesFeaturePlugIn : IFeaturePlugIn, ISupportCustomConfiguration<VaultPagesConfiguration>, ISupportDefaultCustomConfiguration
{
    /// <inheritdoc/>
    public VaultPagesConfiguration? Configuration { get; set; }

    /// <inheritdoc />
    public object CreateDefaultConfig() => new VaultPagesConfiguration();
}
