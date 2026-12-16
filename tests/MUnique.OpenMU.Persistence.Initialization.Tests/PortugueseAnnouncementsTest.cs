// <copyright file="PortugueseAnnouncementsTest.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Tests;

using System.Globalization;
using System.Text.Json;
using MUnique.OpenMU.GameLogic.PlugIns;
using MUnique.OpenMU.GameLogic.PlugIns.PeriodicTasks;
using MUnique.OpenMU.Interfaces;
using MUnique.OpenMU.Persistence.Initialization.Updates;

/// <summary>
/// Tests for the Portuguese texts of the announcements (<see cref="AnnouncementTranslations"/>).
/// </summary>
[TestFixture]
public class PortugueseAnnouncementsTest
{
    /// <summary>
    /// Tests that a default configuration gives the players the announcement in their language.
    /// </summary>
    [Test]
    public void DefaultConfigurationIsTranslated()
    {
        var message = BloodCastleStartConfiguration.Default.EntranceOpenedMessage;

        Assert.That(message.GetTranslation(new CultureInfo("pt")), Is.EqualTo("A entrada do Blood Castle está aberta e fecha em {0} minuto(s)."));
        Assert.That(message.GetTranslation(new CultureInfo("en")), Is.EqualTo("Blood Castle entrance is open and closes in {0} minute(s)."));
    }

    /// <summary>
    /// Tests that the update adds the translation to a stored English text once, and keeps texts an operator changed.
    /// </summary>
    [Test]
    public void UpdateTranslatesStoredEnglishTextsOnce()
    {
        var stored = JsonSerializer.Serialize(new { StartMessage = "Happy Hour event has been started!", EndMessage = "Happy Hour has ended, see you!" });

        var once = AddPortugueseAnnouncementsUpdatePlugIn.AddTranslations(stored);
        var twice = AddPortugueseAnnouncementsUpdatePlugIn.AddTranslations(once);

        var result = JsonDocument.Parse(twice).RootElement;
        Assert.That(new LocalizedString(result.GetProperty("StartMessage").GetString()).GetTranslation(new CultureInfo("pt")), Is.EqualTo("O Happy Hour começou!"));
        Assert.That(result.GetProperty("EndMessage").GetString(), Is.EqualTo("Happy Hour has ended, see you!"));
        Assert.That(twice, Is.EqualTo(once));
    }

    /// <summary>
    /// Tests that the Portuguese texts keep the placeholders of the English ones.
    /// </summary>
    [Test]
    public void TranslationsKeepThePlaceholders()
    {
        foreach (var (english, portuguese) in AnnouncementTranslations.Portuguese)
        {
            var placeholders = System.Text.RegularExpressions.Regex.Matches(english, @"\{[^}]+\}").Select(m => m.Value);
            Assert.That(placeholders.All(portuguese.Contains), Is.True, english);
        }
    }
}
