// <copyright file="JewelOfFullConsumeHandlerPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlayerActions.ItemConsumeActions.CustomJewels;

using System.Runtime.InteropServices;
using MUnique.OpenMU.DataModel.Configuration.Items;
using MUnique.OpenMU.GameLogic.Properties;
using MUnique.OpenMU.Persistence;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// The Jewel of Full: gives an item everything at once: the configured maximum level (+15), its skill, luck, the highest additional option (+16) and excellent options up to the configured maximum.
/// </summary>
[Guid("A0C1E7B2-4D3F-4A8E-9B61-1C2D3E4F5A07")]
[PlugIn]
[Display(Name = nameof(PlugInResources.JewelOfFullConsumeHandlerPlugIn_Name), Description = nameof(PlugInResources.JewelOfFullConsumeHandlerPlugIn_Description), ResourceType = typeof(PlugInResources))]
public class JewelOfFullConsumeHandlerPlugIn : CustomJewelConsumeHandlerPlugInBase
{
    /// <inheritdoc />
    public override ItemIdentifier Key => new(FirstItemNumber + 6, ItemGroup);

    /// <inheritdoc />
    protected internal override bool CanImprove(Item item)
        => item.Level < this.MaximumLevelOf(item)
           || (!item.HasSkill && item.CanHaveSkill())
           || (LuckOptionOf(item) is not null && item.ItemOptions.All(o => o.ItemOption?.OptionType != ItemOptionTypes.Luck))
           || CanRaiseAdditionalOption(item)
           || (ExcellentOptionCountOf(item) < this.EffectiveConfiguration.MaximumExcellentOptions && MissingExcellentOptionsOf(item).Count > 0);

    /// <inheritdoc />
    protected internal override void Improve(Item item, IContext context)
    {
        item.Level = Math.Max(item.Level, this.MaximumLevelOf(item));
        if (item.CanHaveSkill())
        {
            item.HasSkill = true;
        }

        if (LuckOptionOf(item) is { } luck && item.ItemOptions.All(o => o.ItemOption?.OptionType != ItemOptionTypes.Luck))
        {
            AddOption(item, luck, 0, context);
        }

        this.RaiseAdditionalOption(item, true, context);
        while (ExcellentOptionCountOf(item) < this.EffectiveConfiguration.MaximumExcellentOptions && AddRandomExcellentOption(item, context))
        {
            // One more excellent option per round, until the maximum or all options of the item.
        }
    }
}
