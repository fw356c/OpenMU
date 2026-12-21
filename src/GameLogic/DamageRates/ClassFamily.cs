// <copyright file="ClassFamily.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.DamageRates;

/// <summary>
/// The family of a character class: the class with its evolutions, e.g. the dark wizard, the soul master and the grand master.
/// </summary>
public enum ClassFamily
{
    /// <summary>
    /// The dark wizard, soul master and grand master.
    /// </summary>
    DarkWizard = 0,

    /// <summary>
    /// The dark knight, blade knight and blade master.
    /// </summary>
    DarkKnight = 1,

    /// <summary>
    /// The fairy elf, muse elf and high elf.
    /// </summary>
    FairyElf = 2,

    /// <summary>
    /// The magic gladiator and duel master.
    /// </summary>
    MagicGladiator = 3,

    /// <summary>
    /// The dark lord and lord emperor.
    /// </summary>
    DarkLord = 4,

    /// <summary>
    /// The summoner, bloody summoner and dimension master.
    /// </summary>
    Summoner = 5,

    /// <summary>
    /// The rage fighter and fist master.
    /// </summary>
    RageFighter = 6,
}
