// <copyright file="RouletteConfiguration.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.Roulette;

/// <summary>
/// The configuration of the roulette.
/// </summary>
public class RouletteConfiguration
{
    /// <summary>
    /// Gets or sets what a spin costs: an item (<see cref="CoinGroup"/>, <see cref="CoinNumber"/> and <see cref="CoinLevel"/>), zen,
    /// WCoin or goblin points.
    /// </summary>
    public RouletteCurrency Currency { get; set; } = RouletteCurrency.Item;

    /// <summary>
    /// Gets or sets the amount of the currency a spin costs.
    /// </summary>
    public int Price { get; set; } = 1;

    /// <summary>
    /// Gets or sets the highest number of spins at once (the button "x10" of the client); each costs the <see cref="Price"/>.
    /// </summary>
    public byte MaximumSpinsAtOnce { get; set; } = 10;

    /// <summary>
    /// Gets or sets the lowest rarity of a prize which is announced to all players when it is won.
    /// </summary>
    public RouletteRarity AnnouncedRarity { get; set; } = RouletteRarity.Epic;

    /// <summary>
    /// Gets or sets the time after a spin at which the prize is announced, which is when the roulette of the client stops.
    /// </summary>
    public TimeSpan AnnouncementDelay { get; set; } = TimeSpan.FromSeconds(6);

    /// <summary>
    /// Gets or sets the group of the item which a spin costs, by default the lucky coin.
    /// </summary>
    public byte CoinGroup { get; set; } = 14;

    /// <summary>
    /// Gets or sets the number of the item which a spin costs, by default the lucky coin.
    /// </summary>
    public short CoinNumber { get; set; } = 100;

    /// <summary>
    /// Gets or sets the level of the item which a spin costs.
    /// </summary>
    public byte CoinLevel { get; set; }

    /// <summary>
    /// Gets or sets the prizes.
    /// </summary>
    public IList<RoulettePrize> Prizes { get; set; } = CreateDefaultPrizes();

    /// <summary>
    /// Creates the default prizes, the jewels, the custom jewels and the talismans of the wings.
    /// </summary>
    /// <returns>The default prizes.</returns>
    public static IList<RoulettePrize> CreateDefaultPrizes() =>
    [
        Create(12, 15, 25, RouletteRarity.Common), // Jewel of Chaos
        Create(14, 13, 20, RouletteRarity.Uncommon), // Jewel of Bless
        Create(14, 14, 20, RouletteRarity.Uncommon), // Jewel of Soul
        Create(14, 16, 10, RouletteRarity.Rare), // Jewel of Life
        Create(14, 22, 8, RouletteRarity.Rare), // Jewel of Creation
        Create(14, 31, 6, RouletteRarity.Rare), // Jewel of Guardian
        Create(14, 41, 5, RouletteRarity.Epic), // Gemstone
        Create(14, 42, 4, RouletteRarity.Epic), // Jewel of Harmony
        Create(14, 44, 2, RouletteRarity.Legendary), // Higher refine stone
        .. CreateCustomJewelPrizes(),
        .. CreateWingTalismanPrizes(),
    ];

    /// <summary>
    /// Creates the prizes of the custom jewels of the Season 2 server (item group 14, numbers 180 to 186): the stronger
    /// a jewel, the rarer it is.
    /// </summary>
    /// <returns>The prizes of the custom jewels.</returns>
    public static IList<RoulettePrize> CreateCustomJewelPrizes() =>
    [
        Create(14, 180, 6, RouletteRarity.Rare), // Jewel of Level
        Create(14, 181, 6, RouletteRarity.Rare), // Jewel of Skill
        Create(14, 182, 6, RouletteRarity.Rare), // Jewel of Luck
        Create(14, 183, 5, RouletteRarity.Rare), // Jewel of Additional
        Create(14, 184, 3, RouletteRarity.Epic), // Jewel of Excellent
        Create(14, 185, 2, RouletteRarity.Epic), // Jewel of Ancient
        Create(14, 186, 1, RouletteRarity.Legendary), // Jewel of Full
        Create(14, 187, 2, RouletteRarity.Epic), // Jewel of Wing
    ];

    /// <summary>
    /// Creates the prizes of the talismans of the wings of the Season 2 server (item group 13): put into the mix of the
    /// wings, a talisman makes the mix give its wing. The higher the level of the wing, the rarer its talisman.
    /// </summary>
    /// <returns>The prizes of the talismans of the wings.</returns>
    public static IList<RoulettePrize> CreateWingTalismanPrizes() =>
    [
        Create(13, 83, 2, RouletteRarity.Rare), // Talisman of Wings of Satan
        Create(13, 84, 2, RouletteRarity.Rare), // Talisman of Wings of Heaven
        Create(13, 85, 2, RouletteRarity.Rare), // Talisman of Wings of Elf
        Create(13, 88, 1, RouletteRarity.Epic), // Talisman of Wings of Dragon
        Create(13, 89, 1, RouletteRarity.Epic), // Talisman of Wings of Soul
        Create(13, 90, 1, RouletteRarity.Epic), // Talisman of Wings of Spirits
        Create(13, 92, 1, RouletteRarity.Epic), // Talisman of Wings of Darkness
        Create(13, 200, 1, RouletteRarity.Legendary), // Talisman of Wing of Storm
        Create(13, 201, 1, RouletteRarity.Legendary), // Talisman of Wing of Eternal
        Create(13, 202, 1, RouletteRarity.Legendary), // Talisman of Wing of Illusion
        Create(13, 203, 1, RouletteRarity.Legendary), // Talisman of Wing of Ruin
        Create(13, 87, 1, RouletteRarity.Legendary), // Talisman of Cape of Emperor
    ];

    private static RoulettePrize Create(byte group, short number, int weight, RouletteRarity rarity) => new()
    {
        ItemGroup = group,
        ItemNumber = number,
        Weight = weight,
        Rarity = rarity,
    };
}
