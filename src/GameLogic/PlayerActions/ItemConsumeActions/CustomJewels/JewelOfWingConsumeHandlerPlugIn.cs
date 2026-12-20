// <copyright file="JewelOfWingConsumeHandlerPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlayerActions.ItemConsumeActions.CustomJewels;

using System.Runtime.InteropServices;
using MUnique.OpenMU.GameLogic.Properties;
using MUnique.OpenMU.Persistence;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// The Jewel of Wing: gives a wing of the second or third level or a cape one more of its excellent wing options,
/// e.g. more health, more mana or the chance to ignore the defense, until it has all of them.
/// </summary>
[Guid("A0C1E7B2-4D3F-4A8E-9B61-1C2D3E4F5A08")]
[PlugIn]
[Display(Name = nameof(PlugInResources.JewelOfWingConsumeHandlerPlugIn_Name), Description = nameof(PlugInResources.JewelOfWingConsumeHandlerPlugIn_Description), ResourceType = typeof(PlugInResources))]
public class JewelOfWingConsumeHandlerPlugIn : CustomJewelConsumeHandlerPlugInBase
{
    /// <inheritdoc />
    public override ItemIdentifier Key => new(FirstItemNumber + 7, ItemGroup);

    /// <inheritdoc />
    protected internal override bool CanImprove(Item item) => item.IsWing() && MissingWingOptionsOf(item).Count > 0;

    /// <inheritdoc />
    protected internal override void Improve(Item item, IContext context) => AddRandomWingOption(item, context);
}
