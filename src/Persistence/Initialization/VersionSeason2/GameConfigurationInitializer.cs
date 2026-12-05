// <copyright file="GameConfigurationInitializer.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.VersionSeason2;

using MUnique.OpenMU.DataModel.Configuration;

/// <summary>
/// Initializes the game configuration for Season 2.
/// </summary>
/// <remarks>
/// Season 2 lies between 0.97d and Season 6, and nearly all of its content already exists in the data of Season 6.
/// So the Season 6 data is created and the content which was introduced after Season 2 is deactivated,
/// based on <see cref="IntroducedGameVersions"/>.
/// </remarks>
public class GameConfigurationInitializer : VersionSeasonSix.GameConfigurationInitializer
{
    /// <summary>
    /// Initializes a new instance of the <see cref="GameConfigurationInitializer"/> class.
    /// </summary>
    /// <param name="context">The context.</param>
    /// <param name="gameConfiguration">The game configuration.</param>
    public GameConfigurationInitializer(IContext context, GameConfiguration gameConfiguration)
        : base(context, gameConfiguration)
    {
    }

    /// <inheritdoc/>
    public override void Initialize()
    {
        base.Initialize();

        // The versions are applied by the data initialization after this initializer, too. It only sets unknown versions,
        // so applying it here already doesn't change the outcome.
        IntroducedGameVersions.Apply(this.GameConfiguration);
        GameVersionRestriction.Apply(this.GameConfiguration, GameVersion.Season2);
    }
}
