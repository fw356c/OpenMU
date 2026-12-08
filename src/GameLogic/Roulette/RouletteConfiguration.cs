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
    /// Gets or sets the group of the item which a spin costs, by default the lucky coin.
    /// </summary>
    public byte CoinGroup { get; set; } = 14;

    /// <summary>
    /// Gets or sets the number of the item which a spin costs, by default the lucky coin.
    /// </summary>
    public short CoinNumber { get; set; } = 100;

    /// <summary>
    /// Gets or sets the prizes.
    /// </summary>
    public IList<RoulettePrize> Prizes { get; set; } = CreateDefaultPrizes();

    /// <summary>
    /// Creates the default prizes, the jewels.
    /// </summary>
    /// <returns>The default prizes.</returns>
    public static IList<RoulettePrize> CreateDefaultPrizes() =>
    [
        Create(12, 15, 25), // Jewel of Chaos
        Create(14, 13, 20), // Jewel of Bless
        Create(14, 14, 20), // Jewel of Soul
        Create(14, 16, 10), // Jewel of Life
        Create(14, 22, 8), // Jewel of Creation
        Create(14, 31, 6), // Jewel of Guardian
        Create(14, 41, 5), // Gemstone
        Create(14, 42, 4), // Jewel of Harmony
        Create(14, 44, 2), // Higher refine stone
    ];

    private static RoulettePrize Create(byte group, short number, int weight) => new()
    {
        ItemGroup = group,
        ItemNumber = number,
        Weight = weight,
    };
}
