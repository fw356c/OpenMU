// <copyright file="RouletteAction.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.Roulette;

using MUnique.OpenMU.GameLogic.Views.Inventory;
using MUnique.OpenMU.Interfaces;

/// <summary>
/// Spins the roulette: consumes one coin and gives a random prize of the <see cref="RouletteConfiguration"/>.
/// </summary>
public class RouletteAction
{
    /// <summary>
    /// Spins the roulette.
    /// </summary>
    /// <param name="player">The player.</param>
    /// <returns>The won item; <c>null</c>, if the roulette couldn't be spun.</returns>
    public async ValueTask<Item?> SpinAsync(Player player)
    {
        if (player.GameContext.FeaturePlugIns.GetPlugIn<RouletteFeaturePlugIn>()?.Configuration is not { } configuration
            || configuration.Prizes.Sum(p => Math.Max(p.Weight, 0)) <= 0)
        {
            await player.ShowLocalizedBlueMessageAsync(nameof(PlayerMessage.RouletteDisabled)).ConfigureAwait(false);
            return null;
        }

        if (player.Inventory is not { } inventory || player.PlayerState.CurrentState != PlayerState.EnteredWorld)
        {
            return null;
        }

        if (GetCoin(player, configuration) is not { } coin)
        {
            await player.ShowLocalizedBlueMessageAsync(nameof(PlayerMessage.RouletteNoCoin)).ConfigureAwait(false);
            return null;
        }

        var prize = DrawPrize(configuration.Prizes, Rand.NextInt(0, configuration.Prizes.Sum(p => Math.Max(p.Weight, 0))));
        if (player.GameContext.Configuration.Items.FirstOrDefault(i => i.Group == prize.ItemGroup && i.Number == prize.ItemNumber) is not { } definition)
        {
            player.Logger.LogWarning("The roulette prize {group}/{number} refers to an item which doesn't exist.", prize.ItemGroup, prize.ItemNumber);
            await player.ShowLocalizedBlueMessageAsync(nameof(PlayerMessage.RouletteDisabled)).ConfigureAwait(false);
            return null;
        }

        var item = player.PersistenceContext.CreateNew<Item>();
        item.Definition = definition;
        item.Level = Math.Min(prize.ItemLevel, definition.MaximumItemLevel);
        item.Durability = item.IsStackable() ? 1 : definition.Durability;

        // The prize is added before the coin is removed, so that the player keeps the coin when it fails.
        if (!await inventory.AddItemAsync(item).ConfigureAwait(false))
        {
            await player.PersistenceContext.DeleteAsync(item).ConfigureAwait(false);
            await player.ShowLocalizedBlueMessageAsync(nameof(PlayerMessage.RouletteInventoryFull)).ConfigureAwait(false);
            return null;
        }

        await RemoveOneCoinAsync(player, coin).ConfigureAwait(false);
        await player.InvokeViewPlugInAsync<IItemAppearPlugIn>(p => p.ItemAppearAsync(item)).ConfigureAwait(false);
        await player.ShowLocalizedBlueMessageAsync(nameof(PlayerMessage.RouletteWon), definition.Name.GetTranslation(player.Culture), item.Level).ConfigureAwait(false);
        player.Logger.LogInformation("Player {player} won {item} at the roulette.", player, item);
        return item;
    }

    /// <summary>
    /// Draws the prize at the position of the roll among the weights of the prizes.
    /// </summary>
    /// <param name="prizes">The prizes.</param>
    /// <param name="roll">The roll, from 0 to the sum of the weights, exclusive.</param>
    /// <returns>The prize.</returns>
    internal static RoulettePrize DrawPrize(IList<RoulettePrize> prizes, int roll)
    {
        foreach (var prize in prizes)
        {
            var weight = Math.Max(prize.Weight, 0);
            if (roll < weight)
            {
                return prize;
            }

            roll -= weight;
        }

        return prizes.Last(p => p.Weight > 0);
    }

    private static Item? GetCoin(Player player, RouletteConfiguration configuration) =>
        player.Inventory?.Items.FirstOrDefault(item => item.Definition is { } definition
                                                       && definition.Group == configuration.CoinGroup
                                                       && definition.Number == configuration.CoinNumber
                                                       && item.Durability > 0);

    private static async ValueTask RemoveOneCoinAsync(Player player, Item coin)
    {
        if (coin.IsStackable() && coin.Durability > 1)
        {
            coin.Durability--;
            await player.InvokeViewPlugInAsync<IItemDurabilityChangedPlugIn>(p => p.ItemDurabilityChangedAsync(coin, false)).ConfigureAwait(false);
            return;
        }

        await player.DestroyInventoryItemAsync(coin).ConfigureAwait(false);
    }
}
