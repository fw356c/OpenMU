// <copyright file="UpdateSeason2MasterEventsPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Updates;

using System.Runtime.InteropServices;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// Activates the events of the characters of the third class in a Season 2 database: Blood Castle 8, Devil Square 7
/// and Chaos Castle 7, with their maps and monsters.
/// </summary>
/// <remarks>
/// The client sends the request for these levels for every character of the third class (e.g. Blade Master), and
/// the merchants of Season 2 sell their tickets (Invisibility Cloak +8, Devil's Invitation +7). As they were
/// deactivated as content of season 3, such a character couldn't enter any of these events, and the client
/// told him to bring the invitation, although he had it.
/// </remarks>
[PlugIn]
[Display(Name = PlugInName, Description = PlugInDescription)]
[Guid("8E2B5C71-4A9D-4F36-B1E8-27C9D04A6F53")]
public class UpdateSeason2MasterEventsPlugIn : UpdatePlugInBase
{
    /// <summary>
    /// The plug-in name.
    /// </summary>
    internal const string PlugInName = "Update Season 2: events of the third class";

    /// <summary>
    /// The plug-in description.
    /// </summary>
    internal const string PlugInDescription = "This update activates Blood Castle 8, Devil Square 7 and Chaos Castle 7 with their maps and monsters, which the characters of the third class enter with the tickets sold by the merchants.";

    /// <summary>
    /// Gets the events of the characters of the third class, by their type and level.
    /// </summary>
    internal static IReadOnlyList<(MiniGameType Type, byte Level)> MasterEvents { get; } =
    [
        (MiniGameType.BloodCastle, 8),
        (MiniGameType.DevilSquare, 7),
        (MiniGameType.ChaosCastle, 7),
    ];

    /// <inheritdoc />
    public override string Name => PlugInName;

    /// <inheritdoc />
    public override string Description => PlugInDescription;

    /// <inheritdoc />
    public override string DataInitializationKey => VersionSeason2.DataInitialization.Id;

    /// <inheritdoc />
    public override bool IsMandatory => true;

    /// <inheritdoc />
    public override DateTime CreatedAt => new(2026, 12, 27, 18, 0, 0, DateTimeKind.Utc);

    /// <summary>
    /// Determines whether the definition is one of the <see cref="MasterEvents"/>.
    /// </summary>
    /// <param name="definition">The mini game definition.</param>
    /// <returns><c>true</c>, if the definition is one of the events of the third class.</returns>
    internal static bool IsMasterEvent(MiniGameDefinition definition)
        => MasterEvents.Contains((definition.Type, (byte)definition.GameLevel));

    /// <summary>
    /// Activates the <see cref="MasterEvents"/>, their maps and the monsters which they spawn.
    /// </summary>
    /// <param name="gameConfiguration">The game configuration.</param>
    internal static void ActivateMasterEvents(GameConfiguration gameConfiguration)
    {
        foreach (var definition in gameConfiguration.MiniGameDefinitions.Where(IsMasterEvent))
        {
            definition.IsActive = true;
            if (definition.Entrance?.Map is { } map)
            {
                map.IsActive = true;
                foreach (var monster in map.MonsterSpawns.Select(spawn => spawn.MonsterDefinition).OfType<MonsterDefinition>())
                {
                    monster.IsActive = true;
                }
            }

            var eventMonsters = definition.ChangeEvents
                .SelectMany(changeEvent => new[] { changeEvent.TargetDefinition, changeEvent.SpawnArea?.MonsterDefinition })
                .OfType<MonsterDefinition>();
            foreach (var monster in eventMonsters)
            {
                monster.IsActive = true;
            }
        }
    }

    /// <inheritdoc />
    protected override ValueTask ApplyAsync(IContext context, GameConfiguration gameConfiguration)
    {
        ActivateMasterEvents(gameConfiguration);
        return ValueTask.CompletedTask;
    }
}
