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
    /// Creates the default prizes: the jewels in a ladder of rarity, one jewel common, a pack of 10 uncommon, of 20 rare
    /// and of 30 epic, and the custom jewels and talismans of the wings legendary, rarer than every jewel prize.
    /// </summary>
    /// <returns>The default prizes.</returns>
    public static IList<RoulettePrize> CreateDefaultPrizes() =>
    [
        .. CreateJewelPrizes(),
        .. CreateCustomJewelPrizes(),
        .. CreateWingTalismanPrizes(),
    ];

    /// <summary>
    /// Creates the prizes of the jewels: each jewel alone (common) and in its pack of 10 (uncommon), 20 (rare) and 30
    /// (epic), the levels 0, 1 and 2 of the packed jewel. Within a step of the ladder, the jewels keep their order:
    /// Chaos is the most frequent, the higher refine stone the least.
    /// </summary>
    /// <returns>The prizes of the jewels.</returns>
    public static IList<RoulettePrize> CreateJewelPrizes()
    {
        // The jewel, its packed jewel and its share within each step of the ladder.
        (byte Group, short Number, short PackNumber, int Share)[] jewels =
        [
            (12, 15, 141, 25), // Jewel of Chaos
            (14, 13, 30, 20), // Jewel of Bless
            (14, 14, 31, 20), // Jewel of Soul
            (14, 16, 136, 10), // Jewel of Life
            (14, 22, 137, 8), // Jewel of Creation
            (14, 31, 138, 6), // Jewel of Guardian
            (14, 41, 139, 5), // Gemstone
            (14, 42, 140, 4), // Jewel of Harmony
            (14, 44, 143, 2), // Higher refine stone
        ];

        // The weight of a share in each step: one jewel, a pack of 10, of 20 and of 30.
        (byte PackLevel, int Factor, RouletteRarity Rarity)[] steps =
        [
            (0, 40, RouletteRarity.Uncommon),
            (1, 16, RouletteRarity.Rare),
            (2, 6, RouletteRarity.Epic),
        ];

        var prizes = jewels.Select(j => Create(j.Group, j.Number, j.Share * 100, RouletteRarity.Common)).ToList();
        foreach (var step in steps)
        {
            prizes.AddRange(jewels.Select(j => Create(12, j.PackNumber, j.Share * step.Factor, step.Rarity, step.PackLevel)));
        }

        return prizes;
    }

    /// <summary>
    /// Creates the prizes of the custom jewels of the Season 2 server (item group 14, numbers 180 to 187): legendary
    /// and rarer than every jewel prize, and the stronger a jewel, the rarer it is.
    /// </summary>
    /// <returns>The prizes of the custom jewels.</returns>
    public static IList<RoulettePrize> CreateCustomJewelPrizes() =>
    [
        Create(14, 180, 10, RouletteRarity.Legendary), // Jewel of Level
        Create(14, 181, 10, RouletteRarity.Legendary), // Jewel of Skill
        Create(14, 182, 10, RouletteRarity.Legendary), // Jewel of Luck
        Create(14, 183, 8, RouletteRarity.Legendary), // Jewel of Additional
        Create(14, 184, 5, RouletteRarity.Legendary), // Jewel of Excellent
        Create(14, 185, 4, RouletteRarity.Legendary), // Jewel of Ancient
        Create(14, 186, 2, RouletteRarity.Legendary), // Jewel of Full
        Create(14, 187, 4, RouletteRarity.Legendary), // Jewel of Wing
    ];

    /// <summary>
    /// Creates the prizes of the talismans of the wings of the Season 2 server (item group 13): put into the mix of the
    /// wings, a talisman makes the mix give its wing. Extremely rare (legendary): rarer than every jewel prize, and the higher
    /// the level of the wing, the rarer its talisman.
    /// </summary>
    /// <returns>The prizes of the talismans of the wings.</returns>
    public static IList<RoulettePrize> CreateWingTalismanPrizes() =>
    [
        Create(13, 83, 6, RouletteRarity.Legendary), // Talisman of Wings of Satan
        Create(13, 84, 6, RouletteRarity.Legendary), // Talisman of Wings of Heaven
        Create(13, 85, 6, RouletteRarity.Legendary), // Talisman of Wings of Elf
        Create(13, 88, 4, RouletteRarity.Legendary), // Talisman of Wings of Dragon
        Create(13, 89, 4, RouletteRarity.Legendary), // Talisman of Wings of Soul
        Create(13, 90, 4, RouletteRarity.Legendary), // Talisman of Wings of Spirits
        Create(13, 92, 4, RouletteRarity.Legendary), // Talisman of Wings of Darkness
        Create(13, 200, 2, RouletteRarity.Legendary), // Talisman of Wing of Storm
        Create(13, 201, 2, RouletteRarity.Legendary), // Talisman of Wing of Eternal
        Create(13, 202, 2, RouletteRarity.Legendary), // Talisman of Wing of Illusion
        Create(13, 203, 2, RouletteRarity.Legendary), // Talisman of Wing of Ruin
        Create(13, 87, 2, RouletteRarity.Legendary), // Talisman of Cape of Emperor
    ];

    private static RoulettePrize Create(byte group, short number, int weight, RouletteRarity rarity, byte level = 0) => new()
    {
        ItemGroup = group,
        ItemNumber = number,
        ItemLevel = level,
        Weight = weight,
        Rarity = rarity,
    };
}
