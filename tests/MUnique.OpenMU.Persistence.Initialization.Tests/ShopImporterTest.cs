// <copyright file="ShopImporterTest.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Tests;

using System.IO;
using MUnique.OpenMU.Persistence.Initialization.VersionSeason2;

/// <summary>
/// Tests the parsing of <see cref="ShopImporter"/>.
/// </summary>
[TestFixture]
internal class ShopImporterTest
{
    /// <summary>
    /// Tests that the shop manager assigns shop indexes to NPCs.
    /// </summary>
    [Test]
    public void ParsesShopManager()
    {
        const string content = """
            //Index   Npc	Map	X	Y	Comment
            0         251	*	*	*	//Hanzo the Blacksmith
            5         253	*	*	*	//Amy the Potion Girl
            end
            """;

        Assert.That(ShopImporter.ParseShopManager(content), Is.EqualTo(new[] { (0, (short)251), (5, (short)253) }));
    }

    /// <summary>
    /// Tests that the items of a shop are parsed with level, durability, skill, luck and option.
    /// </summary>
    [Test]
    public void ParsesShopItems()
    {
        const string content = """
            0
            //	Section	Type	Level	Dur	Skill	Luck	Option	ExcOp
            0	0	9	0	1	1	2	0	0	255	255	//Kris +9
            14	3	0	255	0	0	0	0	0	255	255	//Small Healing Potion
            end
            """;

        Assert.That(ShopImporter.ParseShop(new StringReader(content)), Is.EqualTo(new[]
        {
            new ShopImporter.Entry(0, 0, 9, 0, true, true, 2),
            new ShopImporter.Entry(14, 3, 0, 255, false, false, 0),
        }));
    }
}
