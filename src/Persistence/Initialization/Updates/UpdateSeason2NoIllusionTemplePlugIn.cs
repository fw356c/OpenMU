// <copyright file="UpdateSeason2NoIllusionTemplePlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Updates;

using System.Runtime.InteropServices;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.GameLogic.PlugIns.PeriodicTasks;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// Deactivates the Illusion Temple of a Season 2 database, with its schedule, its entrance NPC, its tickets and the
/// items of these tickets.
/// </summary>
/// <remarks>
/// Nothing is deleted: inactive items are neither dropped, rewarded nor sold, and an inactive event can't be entered.
/// So the event can be activated again at the admin panel. Players keep the items which they already have.
/// </remarks>
[PlugIn]
[Display(Name = PlugInName, Description = PlugInDescription)]
[Guid("B65D0F0E-1C6B-4E0C-9C52-0E8B7D4A9F31")]
public class UpdateSeason2NoIllusionTemplePlugIn : UpdatePlugInBase
{
    /// <summary>
    /// The plug-in name.
    /// </summary>
    internal const string PlugInName = "Update Season 2: no Illusion Temple";

    /// <summary>
    /// The plug-in description.
    /// </summary>
    internal const string PlugInDescription = "This update deactivates the Illusion Temple: the event, its schedule, the NPC Mirage, the tickets (Scroll of Blood, Illusion Temple Ticket) and the items of the ticket (Old Scroll, Illusion Sorcerer Covenant), which are not dropped, rewarded or sold anymore. All of them can be activated again at the admin panel.";

    /// <summary>
    /// The item group of the <see cref="ItemNumbers"/>.
    /// </summary>
    internal const byte ItemGroup = 13;

    /// <summary>
    /// The number of the NPC Mirage, which opens the entrance dialog of the Illusion Temple.
    /// </summary>
    internal const short MirageNumber = 385;

    /// <summary>
    /// Gets the numbers of the items which are only good for the Illusion Temple: Old Scroll, Illusion Sorcerer
    /// Covenant, Scroll of Blood and the free Illusion Temple Ticket.
    /// </summary>
    internal static IReadOnlyList<short> ItemNumbers { get; } = [49, 50, 51, 61];

    /// <inheritdoc />
    public override string Name => PlugInName;

    /// <inheritdoc />
    public override string Description => PlugInDescription;

    /// <inheritdoc />
    public override string DataInitializationKey => VersionSeason2.DataInitialization.Id;

    /// <inheritdoc />
    public override bool IsMandatory => true;

    /// <inheritdoc />
    public override DateTime CreatedAt => new(2026, 12, 29, 12, 0, 0, DateTimeKind.Utc);

    /// <summary>
    /// Deactivates the Illusion Temple and everything which is only good for it.
    /// </summary>
    /// <param name="gameConfiguration">The game configuration.</param>
    internal static void DeactivateIllusionTemple(GameConfiguration gameConfiguration)
    {
        foreach (var definition in gameConfiguration.MiniGameDefinitions.Where(d => d.Type == MiniGameType.IllusionTemple))
        {
            definition.IsActive = false;
        }

        foreach (var plugInConfiguration in gameConfiguration.PlugInConfigurations.Where(c => c.TypeId == typeof(IllusionTempleStartPlugIn).GUID))
        {
            plugInConfiguration.IsActive = false;
        }

        foreach (var mirage in gameConfiguration.Monsters.Where(m => m.Number == MirageNumber))
        {
            mirage.IsActive = false;
        }

        foreach (var item in gameConfiguration.Items.Where(i => i.Group == ItemGroup && ItemNumbers.Contains(i.Number)))
        {
            item.IsActive = false;
        }
    }

    /// <inheritdoc />
    protected override ValueTask ApplyAsync(IContext context, GameConfiguration gameConfiguration)
    {
        DeactivateIllusionTemple(gameConfiguration);
        return ValueTask.CompletedTask;
    }
}
