// <copyright file="QuizPlugInTest.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Tests;

using MUnique.OpenMU.GameLogic.PlugIns.AutomaticEvents;

/// <summary>
/// Tests the <see cref="QuizPlugIn"/>.
/// </summary>
[TestFixture]
public class QuizPlugInTest
{
    /// <summary>
    /// Tests that upper and lower case, accents and surrounding spaces don't matter in an answer.
    /// </summary>
    /// <param name="answer">The answer of the player.</param>
    /// <param name="expected">The right answer.</param>
    [TestCase("Pacífico", "Pacifico")]
    [TestCase("  pacifico ", "Pacifico")]
    [TestCase("MERCÚRIO", "Mercurio")]
    public void AnswersAreNormalized(string answer, string expected)
    {
        Assert.That(QuizPlugIn.Normalize(answer), Is.EqualTo(QuizPlugIn.Normalize(expected)));
    }

    /// <summary>
    /// Tests that the default configuration contains the questions of the former server, at ten past each hour.
    /// </summary>
    [Test]
    public void DefaultConfigurationHasQuestions()
    {
        var configuration = QuizConfiguration.CreateDefault();
        Assert.Multiple(() =>
        {
            Assert.That(configuration.Questions, Has.Count.EqualTo(30));
            Assert.That(configuration.Timetable, Has.Count.EqualTo(24));
            Assert.That(configuration.Timetable[0].Add(configuration.PreStartMessageDelay), Is.EqualTo(new TimeOnly(0, 10)));
        });
    }

    /// <summary>
    /// Tests that the default item rain drops its 18 lots ten seconds apart.
    /// </summary>
    [Test]
    public void DefaultItemRainHasLotsTenSecondsApart()
    {
        var lots = ItemRainConfiguration.CreateDefault().Lots;
        Assert.That(lots.Select(l => l.DelaySeconds), Is.EqualTo(Enumerable.Range(0, 18).Select(i => i * 10)));
    }
}
