// <copyright file="JewelBankFeaturePlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.JewelBank;

using System.Runtime.InteropServices;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// The jewel bank, in which an account keeps any number of jewels, outside of the vault and the inventory.
/// </summary>
[PlugIn]
[Display(Name = nameof(PlugInResources.JewelBankFeaturePlugIn_Name), Description = nameof(PlugInResources.JewelBankFeaturePlugIn_Description), ResourceType = typeof(PlugInResources))]
[Guid("A61F3D92-8C47-4E05-B2D9-1E7C5A4B8F36")]
public class JewelBankFeaturePlugIn : IFeaturePlugIn, ISupportCustomConfiguration<JewelBankConfiguration>, ISupportDefaultCustomConfiguration
{
    /// <inheritdoc/>
    public JewelBankConfiguration? Configuration { get; set; }

    /// <inheritdoc />
    public object CreateDefaultConfig() => new JewelBankConfiguration();
}
