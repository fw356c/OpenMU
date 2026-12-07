// <copyright file="AutoStatPoints.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlugIns.ChatCommands;

using System.Collections.Concurrent;
using MUnique.OpenMU.AttributeSystem;
using MUnique.OpenMU.GameLogic.PlayerActions.Character;
using MUnique.OpenMU.Interfaces;

/// <summary>
/// Keeps the targets of the automatic stat points, which were set by the chat command /auto, and distributes the
/// available level up points to them. The targets are kept per character while the game server is running.
/// </summary>
public static class AutoStatPoints
{
    private static readonly ConcurrentDictionary<Guid, ConcurrentDictionary<AttributeDefinition, int>> Targets = new();

    private static readonly IncreaseStatsAction IncreaseStatsAction = new();

    /// <summary>
    /// Sets the target value of a stat for the selected character of the player.
    /// </summary>
    /// <param name="player">The player.</param>
    /// <param name="attribute">The stat attribute.</param>
    /// <param name="target">The target value of the stat.</param>
    public static void SetTarget(Player player, AttributeDefinition attribute, int target)
    {
        if (player.SelectedCharacter is { } character)
        {
            Targets.GetOrAdd(character.Id, _ => new ConcurrentDictionary<AttributeDefinition, int>())[attribute] = target;
        }
    }

    /// <summary>
    /// Removes the target of a stat for the selected character of the player.
    /// </summary>
    /// <param name="player">The player.</param>
    /// <param name="attribute">The stat attribute.</param>
    /// <returns><c>true</c>, if a target was removed.</returns>
    public static bool RemoveTarget(Player player, AttributeDefinition attribute)
    {
        return player.SelectedCharacter is { } character
               && Targets.TryGetValue(character.Id, out var targets)
               && targets.TryRemove(attribute, out _);
    }

    /// <summary>
    /// Distributes the available level up points of the selected character to the stats which didn't reach their target yet.
    /// A target is removed when it's reached.
    /// </summary>
    /// <param name="player">The player.</param>
    public static async ValueTask DistributeAsync(Player player)
    {
        if (player.SelectedCharacter is not { } character
            || player.Attributes is not { } attributes
            || !Targets.TryGetValue(character.Id, out var targets))
        {
            return;
        }

        foreach (var (attribute, target) in targets)
        {
            var missing = target - (int)attributes[attribute];
            var amount = Math.Min(Math.Min(missing, character.LevelUpPoints), ushort.MaxValue);
            if (amount > 0)
            {
                await IncreaseStatsAction.IncreaseStatsAsync(player, attribute, (ushort)amount).ConfigureAwait(false);
            }

            if (attributes[attribute] >= target && targets.TryRemove(attribute, out _))
            {
                await player.ShowLocalizedBlueMessageAsync(nameof(PlayerMessage.AutoStatTargetReached), new LocalizedString(attribute.Designation).GetTranslation(player.Culture), target).ConfigureAwait(false);
            }
        }
    }
}
