// <copyright file="AppearanceSerializerSeason2Test.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Tests;

using Moq;
using MUnique.OpenMU.DataModel;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.DataModel.Configuration.Items;
using MUnique.OpenMU.DataModel.Entities;
using MUnique.OpenMU.GameServer.RemoteView;

/// <summary>
/// Tests the wing coding of the <see cref="AppearanceSerializerSeason2"/>.
/// </summary>
[TestFixture]
public class AppearanceSerializerSeason2Test
{
    /// <summary>
    /// Tests the bits of the wings in the 6th and 10th byte.
    /// </summary>
    /// <param name="group">The group of the wings item, or -1 for no wings.</param>
    /// <param name="number">The number of the wings item.</param>
    /// <param name="expectedLevelBits">The expected wing bits of the 6th byte.</param>
    /// <param name="expectedTypeBits">The expected lowest three bits of the 10th byte.</param>
    [TestCase(-1, 0, 0b11, 0)] // no wings
    [TestCase(12, 0, 0b00, 0)] // wings of elf
    [TestCase(12, 1, 0b01, 0)] // wings of heaven
    [TestCase(12, 2, 0b10, 0)] // wings of satan
    [TestCase(12, 3, 0b11, 1)] // wings of spirit
    [TestCase(12, 6, 0b11, 4)] // wings of darkness
    [TestCase(13, 30, 0b11, 5)] // cape of lord
    public void Wings(int group, int number, int expectedLevelBits, int expectedTypeBits)
    {
        var items = new List<ItemAppearance>();
        if (group >= 0)
        {
            items.Add(new ItemAppearance { ItemSlot = InventoryConstants.WingsSlot, Definition = new ItemDefinition { Group = (byte)group, Number = (short)number } });
        }

        var appearanceData = new Mock<IAppearanceData>();
        appearanceData.Setup(a => a.CharacterClass).Returns(new CharacterClass { Number = 4 });
        appearanceData.Setup(a => a.EquippedItems).Returns(items);
        var serializer = new AppearanceSerializerSeason2();
        var data = new byte[serializer.NeededSpace];

        serializer.WriteAppearanceData(data, appearanceData.Object, false);

        Assert.That((data[5] >> 2) & 0b11, Is.EqualTo(expectedLevelBits));
        Assert.That(data[9] & 0b111, Is.EqualTo(expectedTypeBits));
    }
}
