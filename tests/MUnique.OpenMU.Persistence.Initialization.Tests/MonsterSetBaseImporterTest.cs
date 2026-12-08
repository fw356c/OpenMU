// <copyright file="MonsterSetBaseImporterTest.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Tests;

using System.IO;
using MUnique.OpenMU.Persistence.Initialization.VersionSeason2;

/// <summary>
/// Tests the parsing of <see cref="MonsterSetBaseImporter"/>.
/// </summary>
[TestFixture]
internal class MonsterSetBaseImporterTest
{
    private const string File = """
        // NPCS
        0
        //Monster MapNumber Range PositionX PositionY Direction Comment
        254 00 00 118 113 03 //Pasi the Mage
        //236 00 00 130 129 01 //commented out
        end
        1
        003 00 4 180 124 182 125 -1 10 //Spider
        end
        2
        008 01 30 050 123 -1 //Poison Bull Fighter
        end
        4
        459 58 00 145 031 00 //Selupan
        end
        """;

    /// <summary>
    /// Tests that the NPCs, multiple and single monsters are parsed, and comments and other types are ignored.
    /// </summary>
    [Test]
    public void ParsesSections()
    {
        var entries = MonsterSetBaseImporter.Parse(new StringReader(File)).ToList();

        Assert.That(entries, Is.EqualTo(new[]
        {
            new MonsterSetBaseImporter.Entry(254, 0, 0, 118, 113, 118, 113, 3, 1),
            new MonsterSetBaseImporter.Entry(3, 0, 4, 180, 124, 182, 125, -1, 10),
            new MonsterSetBaseImporter.Entry(8, 1, 30, 50, 123, 50, 123, -1, 1),
        }));
    }
}
