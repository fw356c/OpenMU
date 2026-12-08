// <copyright file="AutoReset.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.Resets;

using MUnique.OpenMU.GameLogic.Attributes;
using MUnique.OpenMU.GameLogic.PlugIns.ChatCommands;

/// <summary>
/// The automatic reset, which is turned on with the chat commands /autoreset or /reset auto: the character is reset
/// when it reaches the required level. The setting is an attribute of the character, so it's saved with it, and its
/// experience is reduced while it's on (see the season 2 data initialization).
/// </summary>
public static class AutoReset
{
    /// <summary>
    /// Turns the automatic reset of the selected character on or off.
    /// </summary>
    /// <param name="player">The player.</param>
    /// <returns><c>true</c>, if it's on now.</returns>
    public static bool Toggle(Player player)
    {
        var enabled = !IsEnabled(player);
        SetEnabled(player, enabled);
        return enabled;
    }

    /// <summary>
    /// Turns the automatic reset of the selected character on or off.
    /// </summary>
    /// <param name="player">The player.</param>
    /// <param name="enabled">If set to <c>true</c>, it's turned on.</param>
    public static void SetEnabled(Player player, bool enabled)
    {
        CharacterStatStorage.SetValue(player, Stats.AutoResetActive, enabled ? 1 : 0);
    }

    /// <summary>
    /// Determines whether the automatic reset of the selected character is on.
    /// </summary>
    /// <param name="player">The player.</param>
    /// <returns><c>true</c>, if it's on.</returns>
    public static bool IsEnabled(Player player) => CharacterStatStorage.GetValue(player, Stats.AutoResetActive) > 0;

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
            SetEnabled(player, false);
            await player.ShowLocalizedBlueMessageAsync(nameof(PlayerMessage.AutoResetFailed)).ConfigureAwait(false);
            return;
        }

        await AutoStatPoints.DistributeAsync(player).ConfigureAwait(false);
    }
}
