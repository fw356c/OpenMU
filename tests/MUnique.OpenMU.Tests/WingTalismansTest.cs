// <copyright file="WingTalismansTest.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Tests;

using MUnique.OpenMU.DataModel.Configuration.ItemCrafting;
using MUnique.OpenMU.GameLogic.PlayerActions.Craftings;
using MUnique.OpenMU.GameLogic.PlayerActions.Items;
using BasicModel = MUnique.OpenMU.Persistence.BasicModel;

/// <summary>
/// Tests the talismans of the wings (<see cref="WingTalismans"/>).
/// </summary>
[TestFixture]
public class WingTalismansTest
{
    /// <summary>
    /// A talisman of a wing chooses its wing among the results of the mix.
    /// </summary>
    [Test]
    public void TalismanChoosesItsWing()
    {
        var results = new[] { Result(3), Result(4), Result(5), Result(6) };

        Assert.That(WingTalismans.ChosenResult([Link(13, 88)], results), Is.SameAs(results[2]), "Dragon");
        Assert.That(WingTalismans.ChosenResult([Link(13, 89)], results), Is.SameAs(results[1]), "Soul");
    }

    /// <summary>
    /// Without a talisman, or with the talisman of a wing which the mix doesn't make, the mix chooses at random.
    /// </summary>
    [Test]
    public void OtherItemsChooseNothing()
    {
        var results = new[] { Result(36), Result(37) };

        Assert.That(WingTalismans.ChosenResult([Link(14, 22)], results), Is.Null);
        Assert.That(WingTalismans.ChosenResult([Link(13, 83)], results), Is.Null);
        Assert.That(WingTalismans.ChosenResult([Link(13, 200)], results), Is.SameAs(results[0]), "Storm");
    }

    private static ItemCraftingResultItem Result(short wingNumber) => new BasicModel.ItemCraftingResultItem
    {
        ItemDefinition = new BasicModel.ItemDefinition { Group = 12, Number = wingNumber },
    };

    private static CraftingRequiredItemLink Link(byte group, short number) => new(
        [new BasicModel.Item { Definition = new BasicModel.ItemDefinition { Group = group, Number = number } }],
        new BasicModel.ItemCraftingRequiredItem());
}
