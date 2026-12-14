// <copyright file="CastleSiegeOwnerBenefitPlugInTest.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Tests;

using MUnique.OpenMU.AttributeSystem;
using MUnique.OpenMU.GameLogic;
using MUnique.OpenMU.GameLogic.Attributes;
using MUnique.OpenMU.GameLogic.CastleSiege;

/// <summary>
/// Tests the <see cref="CastleSiegeOwnerBenefitPlugIn"/>.
/// </summary>
[TestFixture]
public class CastleSiegeOwnerBenefitPlugInTest
{
    private static readonly CastleSiegeOwnerBenefitConfiguration Configuration = new()
    {
        ExperienceBonusPercentage = 20,
        ItemDropBonusPercentage = 10,
        CraftingBonusPercentage = 5,
    };

    /// <summary>
    /// Tests that a member of the alliance of the castle owner gets the benefits, and loses them when it's no member anymore.
    /// </summary>
    [Test]
    public async Task MembersGetTheBenefitsAsync()
    {
        var plugIn = new CastleSiegeOwnerBenefitPlugIn();
        var player = await PlayerTestHelper.CreatePlayerAsync().ConfigureAwait(false);
        var attributes = player.Attributes!;

        // The experience rate of a character is based on 1.0, which isn't set up by the test helper.
        attributes.AddElement(new SimpleElement(1, AggregateType.AddRaw), Stats.ExperienceRate);
        var normalExperience = attributes[Stats.ExperienceRate];
        var normalDrop = attributes[Stats.BonusItemDropRate];
        var normalCrafting = attributes[Stats.CraftingBonusPercentage];

        plugIn.ApplyBenefits(player, Configuration, hasBenefits: true);

        Assert.That(attributes[Stats.ExperienceRate], Is.EqualTo(normalExperience * 1.2f).Within(0.0001f));
        Assert.That(attributes[Stats.BonusItemDropRate], Is.EqualTo(normalDrop + 0.1f).Within(0.0001f));
        Assert.That(attributes[Stats.CraftingBonusPercentage], Is.EqualTo(normalCrafting + 5));

        plugIn.ApplyBenefits(player, Configuration, hasBenefits: false);

        Assert.That(attributes[Stats.ExperienceRate], Is.EqualTo(normalExperience));
        Assert.That(attributes[Stats.BonusItemDropRate], Is.EqualTo(normalDrop));
        Assert.That(attributes[Stats.CraftingBonusPercentage], Is.EqualTo(normalCrafting));
    }

    /// <summary>
    /// Tests that the benefits are removed when the player leaves the game.
    /// </summary>
    [Test]
    public async Task BenefitsAreRemovedWhenThePlayerLeavesAsync()
    {
        var plugIn = new CastleSiegeOwnerBenefitPlugIn();
        var player = await PlayerTestHelper.CreatePlayerAsync().ConfigureAwait(false);
        var normalExperience = player.Attributes![Stats.ExperienceRate];
        plugIn.ApplyBenefits(player, Configuration, hasBenefits: true);

        await plugIn.PlayerStateChangedAsync(player, PlayerState.EnteredWorld, PlayerState.Disconnected).ConfigureAwait(false);

        Assert.That(player.Attributes[Stats.ExperienceRate], Is.EqualTo(normalExperience));
    }

    /// <summary>
    /// Tests that players without the castle get no benefits, while the castle siege isn't configured.
    /// </summary>
    [Test]
    public async Task NoBenefitsWithoutCastleSiegeAsync()
    {
        var plugIn = new CastleSiegeOwnerBenefitPlugIn { Configuration = Configuration };
        var player = await PlayerTestHelper.CreatePlayerAsync().ConfigureAwait(false);
        var normalExperience = player.Attributes![Stats.ExperienceRate];

        await plugIn.UpdatePlayerAsync(player, Configuration).ConfigureAwait(false);

        Assert.That(player.Attributes[Stats.ExperienceRate], Is.EqualTo(normalExperience));
    }
}
