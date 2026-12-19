// <copyright file="JewelOfAncientConsumeHandlerPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlayerActions.ItemConsumeActions.CustomJewels;

using System.Runtime.InteropServices;
using MUnique.OpenMU.GameLogic.Properties;
using MUnique.OpenMU.Persistence;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// The Jewel of Ancient: makes an item which isn't ancient yet a part of one of its ancient sets, by chance, with the bonus option of the set.
/// </summary>
[Guid("A0C1E7B2-4D3F-4A8E-9B61-1C2D3E4F5A06")]
[PlugIn]
[Display(Name = nameof(PlugInResources.JewelOfAncientConsumeHandlerPlugIn_Name), Description = nameof(PlugInResources.JewelOfAncientConsumeHandlerPlugIn_Description), ResourceType = typeof(PlugInResources))]
public class JewelOfAncientConsumeHandlerPlugIn : CustomJewelConsumeHandlerPlugInBase
{
    /// <inheritdoc />
    public override ItemIdentifier Key => new(FirstItemNumber + 5, ItemGroup);

    /// <inheritdoc />
    protected internal override bool CanImprove(Item item) => !item.IsAncient() && AncientSetsOf(item).Count > 0;

    /// <inheritdoc />
    protected internal override void Improve(Item item, IContext context)
    {
        var set = AncientSetsOf(item).SelectRandom()!;
        var itemOfSet = set.Items.First(i => Equals(i.ItemDefinition, item.Definition));
        item.ItemSetGroups.Add(itemOfSet);

        // For example: +5 or +10 strength.
        if (itemOfSet.BonusOption is { } bonusOption)
        {
            AddOption(item, bonusOption, bonusOption.LevelDependentOptions.Select(o => o.Level).DefaultIfEmpty(0).SelectRandom(), context);
        }
    }
}
