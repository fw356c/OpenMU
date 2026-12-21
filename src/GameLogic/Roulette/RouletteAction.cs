// <copyright file="RouletteAction.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.Roulette;

using MUnique.OpenMU.DataModel.Configuration.Items;
using MUnique.OpenMU.GameLogic.CoinBalances;
using MUnique.OpenMU.GameLogic.Views;
using MUnique.OpenMU.GameLogic.Views.Inventory;
using MUnique.OpenMU.Interfaces;

/// <summary>
/// The roulette: a spin costs the price of the <see cref="RouletteConfiguration"/> in its currency and gives a random prize.
/// A client with a window for it (<see cref="IRouletteViewPlugIn"/>) runs the roulette to the prize which the server drew.
/// </summary>
public class RouletteAction
{
    /// <summary>
    /// Opens the roulette: shows its window with the prizes and the balance, or spins it at once for a client without the window.
    /// </summary>
    /// <param name="player">The player.</param>
    public async ValueTask OpenAsync(Player player)
    {
        if (player.ViewPlugIns.GetPlugIn<IRouletteViewPlugIn>() is null)
        {
            await this.SpinAsync(player).ConfigureAwait(false);
            return;
        }

        if (await GetConfigurationAsync(player).ConfigureAwait(false) is not { } configuration)
        {
            return;
        }

        var balance = GetBalance(player, configuration);
        await player.InvokeViewPlugInAsync<IRouletteViewPlugIn>(p => p.ShowRouletteAsync(configuration, balance)).ConfigureAwait(false);
    }

    /// <summary>
    /// Spins the roulette.
    /// </summary>
    /// <param name="player">The player.</param>
    /// <returns>The won item; <c>null</c>, if the roulette couldn't be spun.</returns>
    public async ValueTask<Item?> SpinAsync(Player player)
    {
        var won = await this.SpinAsync(player, 1, false).ConfigureAwait(false);
        return won.Count > 0 ? won[0] : null;
    }

    /// <summary>
    /// Spins the roulette several times at once, e.g. ten times. Without the currency or the inventory space for all
    /// spins, it spins none.
    /// </summary>
    /// <param name="player">The player.</param>
    /// <param name="count">The number of spins, up to <see cref="RouletteConfiguration.MaximumSpinsAtOnce"/>.</param>
    /// <returns>The first item of each won prize; empty, if the roulette couldn't be spun.</returns>
    public ValueTask<IReadOnlyList<Item>> SpinManyAsync(Player player, int count) => this.SpinAsync(player, count, true);

    private async ValueTask<IReadOnlyList<Item>> SpinAsync(Player player, int count, bool many)
    {
        async ValueTask<IReadOnlyList<Item>> FailAsync(RouletteSpinResult result, int balance, string? message)
        {
            if (message is not null)
            {
                await player.ShowLocalizedBlueMessageAsync(message).ConfigureAwait(false);
            }

            await ShowResultAsync(player, result, many, [], balance).ConfigureAwait(false);
            return [];
        }

        if (await GetConfigurationAsync(player).ConfigureAwait(false) is not { } configuration
            || player.Inventory is not { } inventory)
        {
            return await FailAsync(RouletteSpinResult.Disabled, 0, null).ConfigureAwait(false);
        }

        if (count < 1 || count > Math.Max(configuration.MaximumSpinsAtOnce, (byte)1))
        {
            return await FailAsync(RouletteSpinResult.Disabled, GetBalance(player, configuration), null).ConfigureAwait(false);
        }

        var price = (long)Math.Max(configuration.Price, 0) * count;
        if (GetBalance(player, configuration) < price)
        {
            return await FailAsync(RouletteSpinResult.NotEnoughCurrency, GetBalance(player, configuration), nameof(PlayerMessage.RouletteNoCoin)).ConfigureAwait(false);
        }

        var totalWeight = configuration.Prizes.Sum(p => Math.Max(p.Weight, 0));
        var prizeIndexes = new List<int>(count);
        var definitions = new List<ItemDefinition>(count);
        for (var spin = 0; spin < count; spin++)
        {
            var prizeIndex = DrawPrizeIndex(configuration.Prizes, Rand.NextInt(0, totalWeight));
            var prize = configuration.Prizes[prizeIndex];
            if (player.GameContext.Configuration.Items.FirstOrDefault(i => i.Group == prize.ItemGroup && i.Number == prize.ItemNumber) is not { } definition)
            {
                player.Logger.LogWarning("The roulette prize {group}/{number} refers to an item which doesn't exist.", prize.ItemGroup, prize.ItemNumber);
                return await FailAsync(RouletteSpinResult.Disabled, GetBalance(player, configuration), nameof(PlayerMessage.RouletteDisabled)).ConfigureAwait(false);
            }

            prizeIndexes.Add(prizeIndex);
            definitions.Add(definition);
        }

        // The prizes are added before the price is taken, so that the player keeps the price when one doesn't fit;
        // then no prize stays in the inventory.
        var itemsOfSpins = prizeIndexes.Select((prizeIndex, spin) => CreatePrizeItems(player, definitions[spin], configuration.Prizes[prizeIndex])).ToList();
        var added = new List<Item>();
        foreach (var item in itemsOfSpins.SelectMany(items => items))
        {
            if (!await inventory.AddItemAsync(item).ConfigureAwait(false))
            {
                foreach (var addedItem in added)
                {
                    await inventory.RemoveItemAsync(addedItem).ConfigureAwait(false);
                }

                foreach (var created in itemsOfSpins.SelectMany(items => items))
                {
                    await player.PersistenceContext.DeleteAsync(created).ConfigureAwait(false);
                }

                return await FailAsync(RouletteSpinResult.InventoryFull, GetBalance(player, configuration), nameof(PlayerMessage.RouletteInventoryFull)).ConfigureAwait(false);
            }

            added.Add(item);
        }

        await PayAsync(player, configuration, (int)price).ConfigureAwait(false);
        if (configuration.Currency is RouletteCurrency.WCoinC or RouletteCurrency.WCoinP or RouletteCurrency.GoblinPoints)
        {
            await player.ShowCoinBalancesAsync().ConfigureAwait(false);
        }

        foreach (var item in added)
        {
            await player.InvokeViewPlugInAsync<IItemAppearPlugIn>(p => p.ItemAppearAsync(item)).ConfigureAwait(false);
        }

        var hasWindow = player.ViewPlugIns.GetPlugIn<IRouletteViewPlugIn>() is not null;
        for (var spin = 0; spin < count; spin++)
        {
            var prize = configuration.Prizes[prizeIndexes[spin]];
            var first = itemsOfSpins[spin][0];
            player.Logger.LogInformation("Player {player} won {prize} at the roulette.", player, prize);
            if (!hasWindow)
            {
                await player.ShowLocalizedBlueMessageAsync(nameof(PlayerMessage.RouletteWon), definitions[spin].Name.GetTranslation(player.Culture), first.Level).ConfigureAwait(false);
            }

            if (prize.Rarity >= configuration.AnnouncedRarity)
            {
                AnnounceLater(player, configuration, definitions[spin].GetNameForLevel(first.Level));
            }
        }

        if (hasWindow)
        {
            // The window shows the prizes when its roulette stops.
            await ShowResultAsync(player, RouletteSpinResult.Won, many, prizeIndexes, GetBalance(player, configuration)).ConfigureAwait(false);
        }

        return itemsOfSpins.Select(items => items[0]).ToList();
    }

    /// <summary>
    /// Gets the amount of the currency of the roulette which the player has.
    /// </summary>
    /// <param name="player">The player.</param>
    /// <param name="configuration">The configuration.</param>
    /// <returns>The amount.</returns>
    internal static int GetBalance(Player player, RouletteConfiguration configuration)
    {
        return configuration.Currency switch
        {
            RouletteCurrency.Zen => player.Money,
            RouletteCurrency.WCoinC => player.Account?.WCoinC ?? 0,
            RouletteCurrency.WCoinP => player.Account?.WCoinP ?? 0,
            RouletteCurrency.GoblinPoints => player.Account?.GoblinPoints ?? 0,
            _ => GetCoins(player, configuration).Sum(GetCoinAmount),
        };
    }

    /// <summary>
    /// Draws the index of the prize at the position of the roll among the weights of the prizes.
    /// </summary>
    /// <param name="prizes">The prizes.</param>
    /// <param name="roll">The roll, from 0 to the sum of the weights, exclusive.</param>
    /// <returns>The index of the prize.</returns>
    internal static int DrawPrizeIndex(IList<RoulettePrize> prizes, int roll)
    {
        for (var i = 0; i < prizes.Count; i++)
        {
            var weight = Math.Max(prizes[i].Weight, 0);
            if (roll < weight)
            {
                return i;
            }

            roll -= weight;
        }

        for (var i = prizes.Count - 1; i >= 0; i--)
        {
            if (prizes[i].Weight > 0)
            {
                return i;
            }
        }

        return 0;
    }

    private static List<Item> CreatePrizeItems(Player player, ItemDefinition definition, RoulettePrize prize)
    {
        var count = Math.Max((int)prize.Count, 1);
        var result = new List<Item>();
        while (result.Count < count)
        {
            var item = player.PersistenceContext.CreateNew<Item>();
            item.Definition = definition;
            item.Level = Math.Min(prize.ItemLevel, definition.MaximumItemLevel);
            result.Add(item);
            if (item.IsStackable())
            {
                // A stackable prize is one stack of its count.
                item.Durability = Math.Min(count, definition.Durability);
                break;
            }

            item.Durability = definition.Durability;
        }

        return result;
    }

    private static async ValueTask<RouletteConfiguration?> GetConfigurationAsync(Player player)
    {
        if (player.GameContext.FeaturePlugIns.GetPlugIn<RouletteFeaturePlugIn>()?.Configuration is not { } configuration
            || configuration.Prizes.Sum(p => Math.Max(p.Weight, 0)) <= 0)
        {
            await player.ShowLocalizedBlueMessageAsync(nameof(PlayerMessage.RouletteDisabled)).ConfigureAwait(false);
            return null;
        }

        if (player.PlayerState.CurrentState != PlayerState.EnteredWorld)
        {
            return null;
        }

        return configuration;
    }

    private static async ValueTask ShowResultAsync(Player player, RouletteSpinResult result, bool many, IReadOnlyList<int> prizeIndexes, int balance)
    {
        if (many)
        {
            await player.InvokeViewPlugInAsync<IRouletteViewPlugIn>(p => p.ShowMultiSpinResultAsync(result, prizeIndexes, balance)).ConfigureAwait(false);
        }
        else
        {
            var prizeIndex = prizeIndexes.Count > 0 ? prizeIndexes[0] : 0;
            await player.InvokeViewPlugInAsync<IRouletteViewPlugIn>(p => p.ShowSpinResultAsync(result, prizeIndex, balance)).ConfigureAwait(false);
        }
    }

    private static void AnnounceLater(Player player, RouletteConfiguration configuration, string itemName)
    {
        var playerName = player.Name;
        var gameContext = player.GameContext;
        var delay = configuration.AnnouncementDelay;
        _ = Task.Run(async () =>
        {
            try
            {
                if (delay > TimeSpan.Zero)
                {
                    await Task.Delay(delay).ConfigureAwait(false);
                }

                await gameContext.ShowGlobalLocalizedMessageAsync(MessageType.GoldenCenter, nameof(PlayerMessage.RouletteAnnouncement), playerName, itemName).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                player.Logger.LogError(ex, "The roulette prize of {player} couldn't be announced.", playerName);
            }
        });
    }

    private static IEnumerable<Item> GetCoins(Player player, RouletteConfiguration configuration) =>
        player.Inventory?.Items.Where(item => item.Definition is { } definition
                                              && definition.Group == configuration.CoinGroup
                                              && definition.Number == configuration.CoinNumber
                                              && item.Level == configuration.CoinLevel
                                              && item.ItemSlot >= InventoryConstants.EquippableSlotsCount
                                              && item.Durability > 0)
        ?? [];

    private static int GetCoinAmount(Item coin) => coin.IsStackable() ? (int)coin.Durability : 1;

    private static async ValueTask PayAsync(Player player, RouletteConfiguration configuration, int price)
    {
        switch (configuration.Currency)
        {
            case RouletteCurrency.Zen:
                player.Money -= price;
                return;
            case RouletteCurrency.WCoinC:
                player.Account!.WCoinC -= price;
                return;
            case RouletteCurrency.WCoinP:
                player.Account!.WCoinP -= price;
                return;
            case RouletteCurrency.GoblinPoints:
                player.Account!.GoblinPoints -= price;
                return;
        }

        var remaining = price;
        foreach (var coin in GetCoins(player, configuration).ToList())
        {
            if (remaining <= 0)
            {
                break;
            }

            var amount = GetCoinAmount(coin);
            if (coin.IsStackable() && amount > remaining)
            {
                coin.Durability -= remaining;
                await player.InvokeViewPlugInAsync<IItemDurabilityChangedPlugIn>(p => p.ItemDurabilityChangedAsync(coin, false)).ConfigureAwait(false);
                return;
            }

            remaining -= amount;
            await player.DestroyInventoryItemAsync(coin).ConfigureAwait(false);
        }
    }
}
