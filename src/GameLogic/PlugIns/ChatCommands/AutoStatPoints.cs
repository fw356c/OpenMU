// <copyright file="AutoStatPoints.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlugIns.ChatCommands;

using System.Collections.Concurrent;
using MUnique.OpenMU.AttributeSystem;
using MUnique.OpenMU.GameLogic.Attributes;
using MUnique.OpenMU.GameLogic.PlayerActions.Character;
using MUnique.OpenMU.Interfaces;

/// <summary>
/// The targets of the automatic stat points, which are set by the chat commands /auto and /reset auto, and the
/// distribution of the available level up points to them. The targets are attributes of the character, so they're
/// saved with it. A target stays when it's reached: after a reset, which sets the stats back to their base values,
/// the points are added again until the target is reached again.
/// </summary>
public static class AutoStatPoints
{
    private static readonly IncreaseStatsAction IncreaseStatsAction = new();

    private static readonly ConcurrentDictionary<Guid, int> NextSinglePointIndex = new();

    private static readonly (AttributeDefinition Stat, AttributeDefinition Target)[] TargetAttributes =
    [
        (Stats.BaseStrength, Stats.AutoStatTargetStrength),
        (Stats.BaseAgility, Stats.AutoStatTargetAgility),
        (Stats.BaseVitality, Stats.AutoStatTargetVitality),
        (Stats.BaseEnergy, Stats.AutoStatTargetEnergy),
        (Stats.BaseLeadership, Stats.AutoStatTargetLeadership),
    ];

    /// <summary>
    /// Sets the target value of a stat for the selected character of the player.
    /// </summary>
    /// <param name="player">The player.</param>
    /// <param name="attribute">The stat attribute.</param>
    /// <param name="target">The target value of the stat.</param>
    public static void SetTarget(Player player, AttributeDefinition attribute, int target)
    {
        if (GetTargetAttribute(attribute) is { } targetAttribute)
        {
            CharacterStatStorage.SetValue(player, targetAttribute, Math.Max(target, 0));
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
        if (GetTargetAttribute(attribute) is not { } targetAttribute || CharacterStatStorage.GetValue(player, targetAttribute) <= 0)
        {
            return false;
        }

        CharacterStatStorage.SetValue(player, targetAttribute, 0);
        return true;
    }

    /// <summary>
    /// Removes all targets of the selected character of the player.
    /// </summary>
    /// <param name="player">The player.</param>
    public static void RemoveAllTargets(Player player)
    {
        foreach (var (_, target) in TargetAttributes)
        {
            CharacterStatStorage.SetValue(player, target, 0);
        }
    }

    /// <summary>
    /// Gets the targets of the stats which the character has.
    /// </summary>
    /// <param name="player">The player.</param>
    /// <returns>The targets by the stat attribute.</returns>
    public static Dictionary<AttributeDefinition, int> GetTargets(Player player)
    {
        var targets = new Dictionary<AttributeDefinition, int>();
        if (player.SelectedCharacter is not { } character)
        {
            return targets;
        }

        foreach (var (stat, targetAttribute) in TargetAttributes)
        {
            var target = (int)CharacterStatStorage.GetValue(player, targetAttribute);
            if (target > 0 && character.Attributes.Any(a => a.Definition == stat))
            {
                targets[stat] = target;
            }
        }

        return targets;
    }

    /// <summary>
    /// Distributes the available level up points of the selected character to the stats which didn't reach their target yet.
    /// </summary>
    /// <param name="player">The player.</param>
    public static async ValueTask DistributeAsync(Player player)
    {
        if (player.SelectedCharacter is not { } character || player.Attributes is not { } attributes)
        {
            return;
        }

        var targets = GetTargets(player);
        if (targets.Count == 0)
        {
            return;
        }

        // The configured maximum of a stat is in the character class; the keys here are the static definitions, which may
        // not know it. Without it, a stat at its maximum would be tried again after each kill.
        foreach (var stat in targets.Keys.ToList())
        {
            if (character.CharacterClass?.GetStatAttribute(stat)?.Attribute?.MaximumValue is { } maximum && maximum > 0)
            {
                targets[stat] = Math.Min(targets[stat], (int)maximum);
            }
        }

        var amounts = SplitPoints(character.Id, targets, attributes, character.LevelUpPoints);
        foreach (var (attribute, amount) in amounts)
        {
            await IncreaseStatsAction.IncreaseStatsAsync(player, attribute, (ushort)Math.Min(amount, ushort.MaxValue)).ConfigureAwait(false);
            if (attributes[attribute] >= GetEffectiveTarget(attribute, targets[attribute]))
            {
                await player.ShowLocalizedBlueMessageAsync(nameof(PlayerMessage.AutoStatTargetReached), new LocalizedString(attribute.Designation).GetTranslation(player.Culture), targets[attribute]).ConfigureAwait(false);
            }
        }
    }

    /// <summary>
    /// Gets the target, limited to the maximum value of the stat, so that no points are given to a stat at its maximum.
    /// </summary>
    private static int GetEffectiveTarget(AttributeDefinition stat, int target) =>
        stat.MaximumValue is { } maximum && maximum > 0 ? Math.Min(target, (int)maximum) : target;

    private static AttributeDefinition? GetTargetAttribute(AttributeDefinition stat) =>
        TargetAttributes.FirstOrDefault(t => t.Stat == stat).Target;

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
            .Select(t => (Attribute: t.Key, Missing: GetEffectiveTarget(t.Key, t.Value) - (int)attributes[t.Key]))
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
