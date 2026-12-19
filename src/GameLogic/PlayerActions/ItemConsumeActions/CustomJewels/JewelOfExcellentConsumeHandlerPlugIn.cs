// <copyright file="JewelOfExcellentConsumeHandlerPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlayerActions.ItemConsumeActions.CustomJewels;

using System.Runtime.InteropServices;
using MUnique.OpenMU.GameLogic.Properties;
using MUnique.OpenMU.Persistence;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// The Jewel of Excellent: gives an item one more excellent option, by chance, up to the configured maximum.
/// </summary>
[Guid("A0C1E7B2-4D3F-4A8E-9B61-1C2D3E4F5A05")]
[PlugIn]
[Display(Name = nameof(PlugInResources.JewelOfExcellentConsumeHandlerPlugIn_Name), Description = nameof(PlugInResources.JewelOfExcellentConsumeHandlerPlugIn_Description), ResourceType = typeof(PlugInResources))]
public class JewelOfExcellentConsumeHandlerPlugIn : CustomJewelConsumeHandlerPlugInBase
{
    /// <inheritdoc />
    public override ItemIdentifier Key => new(FirstItemNumber + 4, ItemGroup);

    /// <inheritdoc />
    protected internal override bool CanImprove(Item item)
        => ExcellentOptionCountOf(item) < this.EffectiveConfiguration.MaximumExcellentOptions && MissingExcellentOptionsOf(item).Count > 0;

    /// <inheritdoc />
    protected internal override void Improve(Item item, IContext context) => AddRandomExcellentOption(item, context);
}
