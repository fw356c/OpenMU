// <copyright file="JewelBankConfiguration.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.JewelBank;

using MUnique.OpenMU.AttributeSystem;
using MUnique.OpenMU.GameLogic.Attributes;

/// <summary>
/// The configuration of the jewel bank.
/// </summary>
public class JewelBankConfiguration
{
    /// <summary>
    /// Gets or sets the jewels which can be kept in the jewel bank.
    /// </summary>
    public IList<JewelBankJewel> Jewels { get; set; } = CreateDefaultJewels();

    /// <summary>
    /// Creates the default jewels, in the order in which the client lists them: chaos, life, bless, soul, guardian, gemstone, harmony, the refine stones and creation, with their packs.
    /// </summary>
    /// <returns>The default jewels.</returns>
    public static IList<JewelBankJewel> CreateDefaultJewels() =>
    [
        Create(0, 12, 15, 12, 141, Stats.JewelBankChaos),
        Create(8, 14, 16, 12, 136, Stats.JewelBankLife),
        Create(1, 14, 13, 12, 30, Stats.JewelBankBless),
        Create(2, 14, 14, 12, 31, Stats.JewelBankSoul),
        Create(3, 14, 31, 12, 138, Stats.JewelBankGuardian),
        Create(4, 14, 41, 12, 139, Stats.JewelBankGemstone),
        Create(5, 14, 42, 12, 140, Stats.JewelBankHarmony),
        Create(6, 14, 43, 12, 142, Stats.JewelBankLowerRefineStone),
        Create(7, 14, 44, 12, 143, Stats.JewelBankHigherRefineStone),
        Create(9, 14, 22, 12, 137, Stats.JewelBankCreation),
    ];

    private static JewelBankJewel Create(byte id, byte group, short number, byte packGroup, short packNumber, AttributeDefinition balance) => new()
    {
        Id = id,
        ItemGroup = group,
        ItemNumber = number,
        PackGroup = packGroup,
        PackNumber = packNumber,
        BalanceAttributeId = balance.Id,
    };
}
