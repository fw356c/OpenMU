// <copyright file="BuffRates.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.DamageRates;

/// <summary>
/// The rates in percent of the power of a buff (a magic effect) which a player gets from another player, by the class of the
/// player who gets it, as servers of the former main have them: e.g. the greater damage of an elf gives a dark knight 40%.
/// </summary>
public class BuffRates
{
    /// <summary>
    /// Gets or sets the number of the magic effect, e.g. 1 for the greater damage, 2 for the greater defense, 4 for the soul
    /// barrier and 130 for the swell life.
    /// </summary>
    public short Effect { get; set; }

    /// <summary>
    /// Gets or sets the rate in percent for dark wizards.
    /// </summary>
    public int ToDarkWizard { get; set; } = 100;

    /// <summary>
    /// Gets or sets the rate in percent for dark knights.
    /// </summary>
    public int ToDarkKnight { get; set; } = 100;

    /// <summary>
    /// Gets or sets the rate in percent for fairy elves.
    /// </summary>
    public int ToFairyElf { get; set; } = 100;

    /// <summary>
    /// Gets or sets the rate in percent for magic gladiators.
    /// </summary>
    public int ToMagicGladiator { get; set; } = 100;

    /// <summary>
    /// Gets or sets the rate in percent for dark lords.
    /// </summary>
    public int ToDarkLord { get; set; } = 100;

    /// <summary>
    /// Gets or sets the rate in percent for summoners.
    /// </summary>
    public int ToSummoner { get; set; } = 100;

    /// <summary>
    /// Gets or sets the rate in percent for rage fighters.
    /// </summary>
    public int ToRageFighter { get; set; } = 100;

    /// <summary>
    /// Gets the rate in percent for the class.
    /// </summary>
    /// <param name="target">The class which gets the buff.</param>
    /// <returns>The rate in percent.</returns>
    public int RateTo(ClassFamily target) => target switch
    {
        ClassFamily.DarkWizard => this.ToDarkWizard,
        ClassFamily.DarkKnight => this.ToDarkKnight,
        ClassFamily.FairyElf => this.ToFairyElf,
        ClassFamily.MagicGladiator => this.ToMagicGladiator,
        ClassFamily.DarkLord => this.ToDarkLord,
        ClassFamily.Summoner => this.ToSummoner,
        ClassFamily.RageFighter => this.ToRageFighter,
        _ => 100,
    };
}
