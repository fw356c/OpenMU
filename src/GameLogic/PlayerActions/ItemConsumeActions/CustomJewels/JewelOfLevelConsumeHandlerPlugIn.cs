// <copyright file="JewelOfLevelConsumeHandlerPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlayerActions.ItemConsumeActions.CustomJewels;

using System.Runtime.InteropServices;
using MUnique.OpenMU.GameLogic.Properties;
using MUnique.OpenMU.Persistence;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// The Jewel of Level: raises the level of an item by one, up to the configured maximum (+15).
/// </summary>
[Guid("A0C1E7B2-4D3F-4A8E-9B61-1C2D3E4F5A01")]
[PlugIn]
[Display(Name = nameof(PlugInResources.JewelOfLevelConsumeHandlerPlugIn_Name), Description = nameof(PlugInResources.JewelOfLevelConsumeHandlerPlugIn_Description), ResourceType = typeof(PlugInResources))]
public class JewelOfLevelConsumeHandlerPlugIn : CustomJewelConsumeHandlerPlugInBase
{
    /// <inheritdoc />
    public override ItemIdentifier Key => new(FirstItemNumber + 0, ItemGroup);

    /// <inheritdoc />
    protected internal override bool CanImprove(Item item) => item.Level < this.MaximumLevelOf(item);

    /// <inheritdoc />
    protected internal override void Improve(Item item, IContext context) => item.Level++;
}
