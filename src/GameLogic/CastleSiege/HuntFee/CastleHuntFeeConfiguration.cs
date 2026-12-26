// <copyright file="CastleHuntFeeConfiguration.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.CastleSiege.HuntFee;

/// <summary>
/// The configuration of the entry fee of the Land of Trials, which the guild master of the castle owner sets
/// in the window of its guard: which coins and items he may ask for, and how many of them.
/// </summary>
public class CastleHuntFeeConfiguration
{
    /// <summary>
    /// The highest number of different items of a fee.
    /// </summary>
    /// <remarks>It's the number of item entries of the packets and of the window of the client.</remarks>
    public const int MaximumFeeItemEntries = 4;

    /// <summary>
    /// The highest capacity of the castle chest; the slot of an item is a byte.
    /// </summary>
    public const int MaximumChestCapacity = byte.MaxValue + 1;

    /// <summary>
    /// Gets or sets a value indicating whether the castle owner may ask for WCoin (C).
    /// </summary>
    public bool IsWCoinCAllowed { get; set; } = true;

    /// <summary>
    /// Gets or sets a value indicating whether the castle owner may ask for WCoin (P).
    /// </summary>
    public bool IsWCoinPAllowed { get; set; } = true;

    /// <summary>
    /// Gets or sets a value indicating whether the castle owner may ask for goblin points.
    /// </summary>
    public bool IsGoblinPointsAllowed { get; set; } = true;

    /// <summary>
    /// Gets or sets the highest zen fee.
    /// </summary>
    public int MaximumZen { get; set; } = 10_000_000;

    /// <summary>
    /// Gets or sets the highest WCoin (C) fee.
    /// </summary>
    public int MaximumWCoinC { get; set; } = 100;

    /// <summary>
    /// Gets or sets the highest WCoin (P) fee.
    /// </summary>
    public int MaximumWCoinP { get; set; } = 100;

    /// <summary>
    /// Gets or sets the highest goblin points fee.
    /// </summary>
    public int MaximumGoblinPoints { get; set; } = 1_000;

    /// <summary>
    /// Gets or sets the number of items which the castle chest holds. When it's full, nobody can enter with an item fee
    /// until the guild master of the castle owner takes items out of it.
    /// </summary>
    public int ChestCapacity { get; set; } = 120;

    /// <summary>
    /// Gets or sets the items which the castle owner may ask for.
    /// </summary>
    public IList<CastleHuntFeeAllowedItem> AllowedItems { get; set; } = CreateDefaultAllowedItems();

    /// <summary>
    /// Creates the default allowed items: the jewels of bless, soul, chaos, life and creation, up to 10 of each.
    /// </summary>
    /// <returns>The default allowed items.</returns>
    public static IList<CastleHuntFeeAllowedItem> CreateDefaultAllowedItems() =>
    [
        new() { ItemGroup = 14, ItemNumber = 13 },
        new() { ItemGroup = 14, ItemNumber = 14 },
        new() { ItemGroup = 12, ItemNumber = 15 },
        new() { ItemGroup = 14, ItemNumber = 16 },
        new() { ItemGroup = 14, ItemNumber = 22 },
    ];

    /// <summary>
    /// Determines whether a coin type may be asked for.
    /// </summary>
    /// <param name="coinType">The coin type.</param>
    /// <returns><see langword="true"/>, if the coin type may be asked for.</returns>
    public bool IsAllowed(CastleHuntFeeCoinType coinType) => coinType switch
    {
        CastleHuntFeeCoinType.Zen => true,
        CastleHuntFeeCoinType.WCoinC => this.IsWCoinCAllowed,
        CastleHuntFeeCoinType.WCoinP => this.IsWCoinPAllowed,
        CastleHuntFeeCoinType.GoblinPoints => this.IsGoblinPointsAllowed,
        _ => false,
    };

    /// <summary>
    /// Gets the highest fee of a coin type; zero, if it may not be asked for.
    /// </summary>
    /// <param name="coinType">The coin type.</param>
    /// <returns>The highest fee.</returns>
    public int GetMaximum(CastleHuntFeeCoinType coinType) => !this.IsAllowed(coinType)
        ? 0
        : Math.Max(
            coinType switch
            {
                CastleHuntFeeCoinType.Zen => this.MaximumZen,
                CastleHuntFeeCoinType.WCoinC => this.MaximumWCoinC,
                CastleHuntFeeCoinType.WCoinP => this.MaximumWCoinP,
                CastleHuntFeeCoinType.GoblinPoints => this.MaximumGoblinPoints,
                _ => 0,
            },
            0);

    /// <summary>
    /// Gets the allowed item entry of an item kind.
    /// </summary>
    /// <param name="group">The group of the item.</param>
    /// <param name="number">The number of the item.</param>
    /// <param name="level">The level of the item.</param>
    /// <returns>The allowed item entry, or <see langword="null"/>, if the item may not be asked for.</returns>
    public CastleHuntFeeAllowedItem? GetAllowedItem(byte group, short number, byte level)
        => this.AllowedItems.FirstOrDefault(i => i.ItemGroup == group && i.ItemNumber == number && i.ItemLevel == level);

    /// <summary>
    /// Gets the effective capacity of the chest.
    /// </summary>
    /// <returns>The effective capacity of the chest.</returns>
    public int GetChestCapacity() => Math.Clamp(this.ChestCapacity, 0, MaximumChestCapacity);
}
