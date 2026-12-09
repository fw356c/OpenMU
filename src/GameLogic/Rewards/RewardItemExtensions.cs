// <copyright file="RewardItemExtensions.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.Rewards;

using MUnique.OpenMU.DataModel.Entities;
using MUnique.OpenMU.GameLogic.Views.Inventory;

/// <summary>
/// Gives <see cref="RewardItem"/>s to players.
/// </summary>
public static class RewardItemExtensions
{
    /// <summary>
    /// Draws one of the rewards by their weights.
    /// </summary>
    /// <param name="rewards">The rewards.</param>
    /// <returns>The drawn reward, or <c>null</c> if there is none with a weight above 0.</returns>
    public static RewardItem? DrawByWeight(this IEnumerable<RewardItem> rewards)
    {
        var candidates = rewards.Where(r => r.Weight > 0).ToList();
        if (candidates.Count == 0)
        {
            return null;
        }

        var roll = Rand.NextInt(0, candidates.Sum(r => r.Weight));
        foreach (var candidate in candidates)
        {
            roll -= candidate.Weight;
            if (roll < 0)
            {
                return candidate;
            }
        }

        return candidates[^1];
    }

    /// <summary>
    /// Puts the reward into the inventory of the player.
    /// </summary>
    /// <param name="player">The player.</param>
    /// <param name="reward">The reward.</param>
    /// <returns>The name of the item, or <c>null</c> if the item doesn't exist or the inventory has no space for it.</returns>
    public static async ValueTask<string?> TryGiveRewardAsync(this Player player, RewardItem reward)
    {
        if (player.Inventory is not { } inventory
            || player.GameContext.Configuration.Items.FirstOrDefault(i => i.Group == reward.ItemGroup && i.Number == reward.ItemNumber && i.IsActive) is not { } definition)
        {
            return null;
        }

        var count = Math.Max((int)reward.Count, 1);
        var given = new List<Item>();
        for (var i = 0; i < count; i++)
        {
            var item = player.PersistenceContext.CreateNew<Item>();
            item.Definition = definition;
            item.Level = Math.Min(reward.Level, definition.MaximumItemLevel);
            var stackable = item.IsStackable();
            item.Durability = stackable ? Math.Min(count, (int)definition.Durability) : definition.Durability;
            if (!await inventory.AddItemAsync(item).ConfigureAwait(false))
            {
                await player.PersistenceContext.DeleteAsync(item).ConfigureAwait(false);
                break;
            }

            given.Add(item);
            if (stackable)
            {
                // The whole count is in this stack.
                break;
            }
        }

        foreach (var item in given)
        {
            await player.InvokeViewPlugInAsync<IItemAppearPlugIn>(p => p.ItemAppearAsync(item)).ConfigureAwait(false);
        }

        if (given.Count == 0)
        {
            return null;
        }

        var name = definition.Name.GetTranslation(player.Culture);
        return reward.Level > 0 ? $"{name} +{reward.Level}" : name;
    }
}
