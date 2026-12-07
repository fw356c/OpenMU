// <copyright file="AutoReset.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.Resets;

using System.Collections.Concurrent;
using MUnique.OpenMU.GameLogic.Attributes;
using MUnique.OpenMU.GameLogic.PlugIns.ChatCommands;

/// <summary>
/// Keeps the characters which turned on the automatic reset with the chat command /autoreset, and resets them
/// when they reach the required level. The setting is kept per character while the game server is running.
/// </summary>
public static class AutoReset
{
    private static readonly ConcurrentDictionary<Guid, bool> EnabledCharacters = new();

    /// <summary>
    /// Turns the automatic reset of the selected character on or off.
    /// </summary>
    /// <param name="player">The player.</param>
    /// <returns><c>true</c>, if it's on now.</returns>
    public static bool Toggle(Player player)
    {
        if (player.SelectedCharacter is not { } character)
        {
            return false;
        }

        if (EnabledCharacters.TryRemove(character.Id, out _))
        {
            return false;
        }

        EnabledCharacters[character.Id] = true;
        return true;
    }

    /// <summary>
    /// Determines whether the automatic reset of the selected character is on.
    /// </summary>
    /// <param name="player">The player.</param>
    /// <returns><c>true</c>, if it's on.</returns>
    public static bool IsEnabled(Player player)
    {
        return player.SelectedCharacter is { } character && EnabledCharacters.ContainsKey(character.Id);
    }

    /// <summary>
    /// Resets the character, if the automatic reset is on and the character reached the required level.
    /// The level up points are added to the stats of the chat command /auto afterwards.
    /// If the reset fails, e.g. because of missing money, the automatic reset is turned off,
    /// so that the failure message isn't shown again after each kill.
    /// </summary>
    /// <param name="player">The player.</param>
    public static async ValueTask TryResetAsync(Player player)
    {
        if (!IsEnabled(player)
            || player.Attributes is not { } attributes
            || player.GameContext.FeaturePlugIns.GetPlugIn<ResetFeaturePlugIn>()?.Configuration is not { } configuration
            || attributes[Stats.Level] < configuration.RequiredLevel)
        {
            return;
        }

        var resetsBefore = attributes[Stats.Resets];
        await new ResetCharacterAction(player).ResetCharacterAsync().ConfigureAwait(false);
        if (attributes[Stats.Resets] <= resetsBefore)
        {
            EnabledCharacters.TryRemove(player.SelectedCharacter!.Id, out _);
            await player.ShowLocalizedBlueMessageAsync(nameof(PlayerMessage.AutoResetFailed)).ConfigureAwait(false);
            return;
        }

        await AutoStatPoints.DistributeAsync(player).ConfigureAwait(false);
    }
}
