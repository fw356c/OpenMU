// <copyright file="JewelOfSkillConsumeHandlerPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlayerActions.ItemConsumeActions.CustomJewels;

using System.Runtime.InteropServices;
using MUnique.OpenMU.GameLogic.Properties;
using MUnique.OpenMU.Persistence;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// The Jewel of Skill: gives an item its skill, if it can have one.
/// </summary>
[Guid("A0C1E7B2-4D3F-4A8E-9B61-1C2D3E4F5A02")]
[PlugIn]
[Display(Name = nameof(PlugInResources.JewelOfSkillConsumeHandlerPlugIn_Name), Description = nameof(PlugInResources.JewelOfSkillConsumeHandlerPlugIn_Description), ResourceType = typeof(PlugInResources))]
public class JewelOfSkillConsumeHandlerPlugIn : CustomJewelConsumeHandlerPlugInBase
{
    /// <inheritdoc />
    public override ItemIdentifier Key => new(FirstItemNumber + 1, ItemGroup);

    /// <inheritdoc />
    protected internal override bool CanImprove(Item item) => !item.HasSkill && item.CanHaveSkill();

    /// <inheritdoc />
    protected internal override void Improve(Item item, IContext context) => item.HasSkill = true;
}
