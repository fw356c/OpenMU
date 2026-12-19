// <copyright file="JewelOfAdditionalConsumeHandlerPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlayerActions.ItemConsumeActions.CustomJewels;

using System.Runtime.InteropServices;
using MUnique.OpenMU.GameLogic.Properties;
using MUnique.OpenMU.Persistence;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// The Jewel of Additional: raises the additional option of an item (+4 damage, defense or recovery) by one level, up to +28, or adds it.
/// </summary>
[Guid("A0C1E7B2-4D3F-4A8E-9B61-1C2D3E4F5A04")]
[PlugIn]
[Display(Name = nameof(PlugInResources.JewelOfAdditionalConsumeHandlerPlugIn_Name), Description = nameof(PlugInResources.JewelOfAdditionalConsumeHandlerPlugIn_Description), ResourceType = typeof(PlugInResources))]
public class JewelOfAdditionalConsumeHandlerPlugIn : CustomJewelConsumeHandlerPlugInBase
{
    /// <inheritdoc />
    public override ItemIdentifier Key => new(FirstItemNumber + 3, ItemGroup);

    /// <inheritdoc />
    protected internal override bool CanImprove(Item item) => CanRaiseAdditionalOption(item);

    /// <inheritdoc />
    protected internal override void Improve(Item item, IContext context) => RaiseAdditionalOption(item, false, context);
}
