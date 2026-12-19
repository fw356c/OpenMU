// <copyright file="JewelOfLuckConsumeHandlerPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlayerActions.ItemConsumeActions.CustomJewels;

using System.Runtime.InteropServices;
using MUnique.OpenMU.DataModel.Configuration.Items;
using MUnique.OpenMU.GameLogic.Properties;
using MUnique.OpenMU.Persistence;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// The Jewel of Luck: gives an item luck, if it can have it.
/// </summary>
[Guid("A0C1E7B2-4D3F-4A8E-9B61-1C2D3E4F5A03")]
[PlugIn]
[Display(Name = nameof(PlugInResources.JewelOfLuckConsumeHandlerPlugIn_Name), Description = nameof(PlugInResources.JewelOfLuckConsumeHandlerPlugIn_Description), ResourceType = typeof(PlugInResources))]
public class JewelOfLuckConsumeHandlerPlugIn : CustomJewelConsumeHandlerPlugInBase
{
    /// <inheritdoc />
    public override ItemIdentifier Key => new(FirstItemNumber + 2, ItemGroup);

    /// <inheritdoc />
    protected internal override bool CanImprove(Item item)
        => LuckOptionOf(item) is not null && item.ItemOptions.All(o => o.ItemOption?.OptionType != ItemOptionTypes.Luck);

    /// <inheritdoc />
    protected internal override void Improve(Item item, IContext context) => AddOption(item, LuckOptionOf(item)!, 0, context);
}
