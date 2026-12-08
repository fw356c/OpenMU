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
/// available level up points evenly to them. The targets are kept per character while the game server is running.
/// </summary>
public static class AutoStatPoints
{
    private static readonly ConcurrentDictionary<Guid, ConcurrentDictionary<AttributeDefinition, int>> Targets = new();

    private static readonly IncreaseStatsAction IncreaseStatsAction = new();

    private static readonly ConcurrentDictionary<Guid, int> NextSinglePointIndex = new();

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

        var amounts = SplitPoints(character.Id, targets, attributes, character.LevelUpPoints);
        foreach (var (attribute, amount) in amounts)
        {
            await IncreaseStatsAction.IncreaseStatsAsync(player, attribute, (ushort)Math.Min(amount, ushort.MaxValue)).ConfigureAwait(false);
        }

        foreach (var (attribute, target) in targets)
        {
            if (attributes[attribute] >= target && targets.TryRemove(attribute, out _))
            {
                await player.ShowLocalizedBlueMessageAsync(nameof(PlayerMessage.AutoStatTargetReached), new LocalizedString(attribute.Designation).GetTranslation(player.Culture), target).ConfigureAwait(false);
            }
        }
    }

    /// <summary>
    /// Splits the available points evenly between the stats which didn't reach their target yet.
    /// When a stat needs less than its share, the rest goes to the others. When the points can't be split
    /// evenly, the remaining single points go to the stats in turns, starting with another stat each time.
    /// </summary>
    /// <param name="characterId">The id of the character, to remember whose turn the next single point is.</param>
    /// <param name="targets">The targets of the stats.</param>
    /// <param name="attributes">The attributes of the character.</param>
    /// <param name="availablePoints">The available level up points.</param>
    /// <returns>The points to add for each stat.</returns>
    internal static Dictionary<AttributeDefinition, int> SplitPoints(Guid characterId, IReadOnlyDictionary<AttributeDefinition, int> targets, IAttributeSystem attributes, int availablePoints)
    {
        var needed = targets
            .OrderBy(t => t.Key.Designation, StringComparer.Ordinal)
            .Select(t => (Attribute: t.Key, Missing: t.Value - (int)attributes[t.Key]))
            .Where(t => t.Missing > 0)
            .ToList();
        var amounts = needed.ToDictionary(t => t.Attribute, _ => 0);
        var points = availablePoints;
        while (points > 0)
        {
            var open = needed.Where(t => amounts[t.Attribute] < t.Missing).ToList();
            if (open.Count == 0)
            {
                break;
            }

            var share = points / open.Count;
            if (share == 0)
            {
                var start = NextSinglePointIndex.GetValueOrDefault(characterId) % open.Count;
                for (var i = 0; i < points; i++)
                {
                    amounts[open[(start + i) % open.Count].Attribute]++;
                }

                NextSinglePointIndex[characterId] = start + points;
                break;
            }

            foreach (var (attribute, missing) in open)
            {
                var amount = Math.Min(share, missing - amounts[attribute]);
                amounts[attribute] += amount;
                points -= amount;
            }
        }

        return amounts.Where(a => a.Value > 0).ToDictionary(a => a.Key, a => a.Value);
    }
}
