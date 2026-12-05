// <copyright file="GameVersionRestriction.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization;

using MUnique.OpenMU.DataModel.Configuration;

/// <summary>
/// Restricts the content of a game configuration to the content which was introduced up to a certain game version.
/// </summary>
/// <remarks>
/// The content isn't deleted, but deactivated, like the content activation of the admin panel does it.
/// Content of an unknown version isn't changed.
/// </remarks>
public static class GameVersionRestriction
{
    /// <summary>
    /// Activates the maps, character classes, monsters, items and mini games which were introduced up to
    /// <paramref name="target"/>, and deactivates the ones which were introduced later.
    /// </summary>
    /// <param name="gameConfiguration">The game configuration.</param>
    /// <param name="target">The target version.</param>
    public static void Apply(GameConfiguration gameConfiguration, GameVersion target)
    {
        foreach (var map in gameConfiguration.Maps.Where(m => m.IntroducedIn != GameVersion.Unknown))
        {
            map.IsActive = map.IntroducedIn <= target;
        }

        foreach (var characterClass in gameConfiguration.CharacterClasses.Where(c => c.IntroducedIn != GameVersion.Unknown))
        {
            characterClass.IsActive = characterClass.IntroducedIn <= target;
        }

        foreach (var monster in gameConfiguration.Monsters.Where(m => m.IntroducedIn != GameVersion.Unknown))
        {
            monster.IsActive = monster.IntroducedIn <= target;
        }

        foreach (var item in gameConfiguration.Items.Where(i => i.IntroducedIn != GameVersion.Unknown))
        {
            item.IsActive = item.IntroducedIn <= target;
        }

        foreach (var miniGame in gameConfiguration.MiniGameDefinitions.Where(m => m.IntroducedIn != GameVersion.Unknown))
        {
            miniGame.IsActive = miniGame.IntroducedIn <= target;
        }
    }
}
