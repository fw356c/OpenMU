// <copyright file="JewelBankItemLevelTest.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Tests;

using MUnique.OpenMU.DataModel.Configuration.Items;
using MUnique.OpenMU.DataModel.Entities;
using MUnique.OpenMU.GameLogic.JewelBank;

/// <summary>
/// Tests that the jewel bank takes items of a level, e.g. the box of kundun +5.
/// </summary>
[TestFixture]
public class JewelBankItemLevelTest
{
    /// <summary>
    /// Tests that only an item of the level of the entry counts.
    /// </summary>
    /// <param name="level">The level of the item.</param>
    /// <param name="expected">The expected count.</param>
    [TestCase(12, 1)]
    [TestCase(0, 0)]
    [TestCase(8, 0)]
    public void OnlyItemsOfTheLevelCount(byte level, int expected)
    {
        var jewel = new JewelBankJewel { ItemGroup = 14, ItemNumber = 11, ItemLevel = 12 };
        var item = new Item { Definition = new ItemDefinition { Group = 14, Number = 11 }, Level = level };

        Assert.That(JewelBankAction.GetJewelCount(jewel, item), Is.EqualTo(expected));
    }
}
