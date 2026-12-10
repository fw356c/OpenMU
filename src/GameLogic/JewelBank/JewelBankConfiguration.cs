// <copyright file="JewelBankConfiguration.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.JewelBank;

/// <summary>
/// The configuration of the jewel bank.
/// </summary>
public class JewelBankConfiguration
{
    /// <summary>
    /// Gets or sets the items which can be kept in the item bank, e.g. jewels with their packs, or a box of kundun +5.
    /// </summary>
    /// <remarks>
    /// The client lists them in this order, and identifies an item by its position in this list.
    /// The balances of the accounts are kept by group, number and level of the item, so an item can be added,
    /// removed or moved without losing a balance.
    /// </remarks>
    public IList<JewelBankJewel> Jewels { get; set; } = CreateDefaultJewels();

    /// <summary>
    /// Creates the default jewels, in the order in which the client lists them: chaos, life, bless, soul, guardian, gemstone, harmony, the refine stones and creation, with their packs.
    /// </summary>
    /// <returns>The default jewels.</returns>
    public static IList<JewelBankJewel> CreateDefaultJewels() =>
    [
        Create(12, 15, 12, 141),
        Create(14, 16, 12, 136),
        Create(14, 13, 12, 30),
        Create(14, 14, 12, 31),
        Create(14, 31, 12, 138),
        Create(14, 41, 12, 139),
        Create(14, 42, 12, 140),
        Create(14, 43, 12, 142),
        Create(14, 44, 12, 143),
        Create(14, 22, 12, 137),
    ];

    private static JewelBankJewel Create(byte group, short number, byte packGroup, short packNumber) => new()
    {
        ItemGroup = group,
        ItemNumber = number,
        PackGroup = packGroup,
        PackNumber = packNumber,
    };
}
