// <copyright file="AddPortugueseAnnouncementsUpdatePlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Updates;

using System.Runtime.InteropServices;
using System.Text.Json;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.GameLogic.PlugIns;
using MUnique.OpenMU.Interfaces;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// Adds the Portuguese texts to the announcements and messages of the stored plugin configurations of a Season 2
/// database, e.g. of the events and the happy hour (<see cref="AnnouncementTranslations"/>). New databases get them
/// from the default configurations. Only texts which are still the English default get the translation, so texts an
/// operator changed stay as they are.
/// </summary>
[PlugIn]
[Display(Name = nameof(MUnique.OpenMU.Persistence.Initialization.Properties.PlugInResources.AddPortugueseAnnouncementsUpdatePlugIn_Name), Description = nameof(MUnique.OpenMU.Persistence.Initialization.Properties.PlugInResources.AddPortugueseAnnouncementsUpdatePlugIn_Description), ResourceType = typeof(MUnique.OpenMU.Persistence.Initialization.Properties.PlugInResources))]
[Guid("5B8E2D47-1C93-4F6A-A0D2-7E3B9C14F865")]
public class AddPortugueseAnnouncementsUpdatePlugIn : UpdatePlugInBase
{
    /// <summary>
    /// The plug-in name.
    /// </summary>
    internal const string PlugInName = "Add Portuguese announcements";

    /// <summary>
    /// The plug-in description.
    /// </summary>
    internal const string PlugInDescription = "This update adds the Portuguese texts to the announcements of the events in the plugin configurations.";

    /// <inheritdoc />
    public override string Name => PlugInName;

    /// <inheritdoc />
    public override string Description => PlugInDescription;

    /// <inheritdoc />
    public override string DataInitializationKey => VersionSeason2.DataInitialization.Id;

    /// <inheritdoc />
    public override bool IsMandatory => true;

    /// <inheritdoc />
    public override DateTime CreatedAt => new(2026, 12, 16, 20, 0, 0, DateTimeKind.Utc);

    /// <summary>
    /// Adds the Portuguese translations to the English texts of a serialized configuration.
    /// </summary>
    /// <param name="customConfiguration">The serialized configuration.</param>
    /// <returns>The configuration with the translations.</returns>
    internal static string AddTranslations(string customConfiguration)
    {
        foreach (var (english, portuguese) in AnnouncementTranslations.Portuguese)
        {
            // The configurations are serialized with the default escaping, so the texts are compared the same way.
            // The quotes make sure that only a whole English text is matched, not one which already has a translation.
            var stored = JsonSerializer.Serialize(english);
            var translated = JsonSerializer.Serialize($"{english}{LocalizedString.Separator}pt={portuguese}");
            customConfiguration = customConfiguration.Replace(stored, translated, StringComparison.Ordinal);
        }

        return customConfiguration;
    }

    /// <inheritdoc />
    protected override ValueTask ApplyAsync(IContext context, GameConfiguration gameConfiguration)
    {
        foreach (var configuration in gameConfiguration.PlugInConfigurations)
        {
            if (configuration.CustomConfiguration is { } customConfiguration)
            {
                var translated = AddTranslations(customConfiguration);
                if (translated != customConfiguration)
                {
                    configuration.CustomConfiguration = translated;
                }
            }
        }

        return ValueTask.CompletedTask;
    }
}
