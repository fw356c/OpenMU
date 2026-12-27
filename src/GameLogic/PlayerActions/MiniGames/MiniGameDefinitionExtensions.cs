// <copyright file="MiniGameDefinitionExtensions.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlayerActions.MiniGames;

using MUnique.OpenMU.GameLogic.Attributes;

/// <summary>
/// Extensions regarding the <see cref="MiniGameDefinition"/>s.
/// </summary>
public static class MiniGameDefinitionExtensions
{
    /// <summary>
    /// Gets the suitable mini game definition for the player and mini game type.
    /// </summary>
    /// <param name="player">The player.</param>
    /// <param name="miniGameType">Type of the mini game.</param>
    /// <param name="eventLevel">The event level.</param>
    /// <returns>The suitable mini game definition.</returns>
    public static MiniGameDefinition? GetSuitableMiniGameDefinition(this Player player, MiniGameType miniGameType, byte eventLevel)
    {
        var definitions = player.GameContext.Configuration.MiniGameDefinitions
            .Where(def => def.Type == miniGameType && def.IsAvailable())
            .ToList();
        return definitions
                   .OrderByDescending(def => def.GameLevel)
                   .FirstOrDefault(def => def.IsInLevelRange(player))
               ?? definitions.FirstOrDefault(def => def.GameLevel == eventLevel);
    }

    /// <summary>
    /// Gets the level of the mini game which the player enters on a request for the specified level: the requested
    /// level, if it's available and the player is in its level range; otherwise the available level whose range
    /// matches the player's level, if there is one.
    /// </summary>
    /// <remarks>
    /// An older client requests the event of the master level (e.g. Blood Castle 8) for every character of the third
    /// class, whatever its level. Where that event isn't available, such a character enters the event of its level,
    /// with the ticket of that level, as a character of the second class.
    /// </remarks>
    /// <param name="player">The player.</param>
    /// <param name="miniGameType">Type of the mini game.</param>
    /// <param name="requestedLevel">The requested level.</param>
    /// <returns>The level of the mini game which the player enters.</returns>
    public static int GetLevelMatchedGameLevel(this Player player, MiniGameType miniGameType, int requestedLevel)
    {
        var requested = player.GameContext.Configuration.MiniGameDefinitions
            .FirstOrDefault(def => def.Type == miniGameType && def.GameLevel == requestedLevel && def.IsAvailable());
        if (requested is not null && requested.IsInLevelRange(player))
        {
            return requestedLevel;
        }

        return player.GameContext.Configuration.MiniGameDefinitions
                   .Where(def => def.Type == miniGameType && def.IsAvailable())
                   .OrderByDescending(def => def.GameLevel)
                   .FirstOrDefault(def => def.IsInLevelRange(player))?.GameLevel
               ?? requestedLevel;
    }

    /// <summary>
    /// Determines whether the mini game is available in the game, which requires that
    /// it's active, and that it has an entrance map which is active, too.
    /// </summary>
    /// <param name="definition">The definition of the mini game.</param>
    /// <returns><c>true</c> if the mini game is available; otherwise, <c>false</c>.</returns>
    public static bool IsAvailable(this MiniGameDefinition definition)
    {
        return definition.IsActive && definition.Entrance?.Map is { IsActive: true };
    }

    /// <summary>
    /// Determines whether the specified player is in level range of the mini game.
    /// </summary>
    /// <param name="definition">The definition of the mini game.</param>
    /// <param name="player">The player.</param>
    /// <returns><c>true</c> if the specified player is in level range; otherwise, <c>false</c>.</returns>
    public static bool IsInLevelRange(this MiniGameDefinition definition, Player player)
    {
        if (definition.RequiresMasterClass && player.SelectedCharacter?.CharacterClass?.IsMasterClass is not true)
        {
            return false;
        }

        var isSpecialCharacter = player.SelectedCharacter!.IsSpecialCharacter();
        if (isSpecialCharacter)
        {
            return player.Level >= definition.MinimumSpecialCharacterLevel
                   && player.Level <= definition.MaximumSpecialCharacterLevel;
        }

        return player.Level >= definition.MinimumCharacterLevel
               && player.Level <= definition.MaximumCharacterLevel;
    }
}