// <copyright file="CharacterStatStorage.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic;

using MUnique.OpenMU.AttributeSystem;

/// <summary>
/// Keeps settings of a character as its attributes, so that they're saved with the character without a change of the
/// database, e.g. the targets of the automatic points.
/// </summary>
public static class CharacterStatStorage
{
    /// <summary>
    /// Gets the value of the attribute of the selected character; 0, if it has none.
    /// </summary>
    /// <param name="player">The player.</param>
    /// <param name="definition">The definition of the attribute.</param>
    /// <returns>The value.</returns>
    public static float GetValue(Player player, AttributeDefinition definition) =>
        player.SelectedCharacter?.Attributes.FirstOrDefault(a => a.Definition?.Id == definition.Id)?.Value ?? 0;

    /// <summary>
    /// Sets the value of the attribute of the selected character, which is created if it has none.
    /// </summary>
    /// <param name="player">The player.</param>
    /// <param name="definition">The definition of the attribute.</param>
    /// <param name="value">The value.</param>
    public static void SetValue(Player player, AttributeDefinition definition, float value)
    {
        if (player.SelectedCharacter is not { } character)
        {
            return;
        }

        if (character.Attributes.FirstOrDefault(a => a.Definition?.Id == definition.Id) is { } attribute)
        {
            attribute.Value = value;
            return;
        }

        if (value == 0)
        {
            return;
        }

        var persistentDefinition = player.GameContext.Configuration.Attributes?.FirstOrDefault(a => a.Id == definition.Id) ?? definition;
        character.Attributes.Add(player.PersistenceContext.CreateNew<StatAttribute>(persistentDefinition, value));
    }
}
