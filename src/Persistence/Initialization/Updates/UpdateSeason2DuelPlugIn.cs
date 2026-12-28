// <copyright file="UpdateSeason2DuelPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Updates;

using System.Runtime.InteropServices;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.GameLogic.PlugIns;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// This update makes the duels work: the players fight where they are, and the duel arena can be activated.
/// </summary>
[PlugIn]
[Display(Name = PlugInName, Description = PlugInDescription)]
[Guid("5D0F9B26-83E7-4C1A-A4D2-7E61B8C3F095")]
public class UpdateSeason2DuelPlugIn : UpdatePlugInBase
{
    /// <summary>
    /// The plug-in name.
    /// </summary>
    internal const string PlugInName = "Update Season 2: duels in place or in the duel arena";

    /// <summary>
    /// The plug-in description.
    /// </summary>
    internal const string PlugInDescription = "This update activates the map of the duel arena, which no warp leads to, and lets the players duel where they are. The plug-in 'Duel Arena' moves the duels to the arena when it's activated.";

    /// <inheritdoc />
    public override string Name => PlugInName;

    /// <inheritdoc />
    public override string Description => PlugInDescription;

    /// <inheritdoc />
    public override string DataInitializationKey => VersionSeason2.DataInitialization.Id;

    /// <inheritdoc />
    public override bool IsMandatory => true;

    /// <inheritdoc />
    public override DateTime CreatedAt => new(2026, 12, 28, 12, 0, 0, DateTimeKind.Utc);

    /// <summary>
    /// Activates the maps of the duel areas, removes an exit into an inactive map (then, the safezone of the arena is
    /// the exit, which is Lorencia), and deactivates the <see cref="DuelArenaFeaturePlugIn"/>.
    /// </summary>
    /// <param name="context">The persistence context.</param>
    /// <param name="gameConfiguration">The game configuration.</param>
    internal static void ConfigureDuels(IContext context, GameConfiguration gameConfiguration)
    {
        if (gameConfiguration.DuelConfiguration is { } duelConfiguration)
        {
            foreach (var map in duelConfiguration.DuelAreas.Select(area => area.FirstPlayerGate?.Map).OfType<GameMapDefinition>())
            {
                map.IsActive = true;
            }

            if (duelConfiguration.Exit?.Map is { IsActive: false })
            {
                duelConfiguration.Exit = null;
            }
        }

        var plugInId = typeof(DuelArenaFeaturePlugIn).GUID;
        var configuration = gameConfiguration.PlugInConfigurations.FirstOrDefault(c => c.TypeId == plugInId);
        if (configuration is null)
        {
            configuration = context.CreateNew<PlugInConfiguration>();
            configuration.TypeId = plugInId;
            gameConfiguration.PlugInConfigurations.Add(configuration);
        }

        configuration.IsActive = false;
    }

    /// <inheritdoc />
    protected override ValueTask ApplyAsync(IContext context, GameConfiguration gameConfiguration)
    {
        ConfigureDuels(context, gameConfiguration);
        return ValueTask.CompletedTask;
    }
}
