// <copyright file="ClassDamageRates.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.DamageRates;

/// <summary>
/// The rates in percent which the damage of a class gets: against monsters, against players, and against each class.
/// </summary>
public class ClassDamageRates
{
    /// <summary>
    /// Gets or sets the class which attacks.
    /// </summary>
    public ClassFamily Class { get; set; }

    /// <summary>
    /// Gets or sets the rate in percent of the damage against monsters.
    /// </summary>
    public int PvmRate { get; set; } = 100;

    /// <summary>
    /// Gets or sets the rate in percent of the damage against players, which is multiplied with the rate against the class of the player.
    /// </summary>
    public int PvpRate { get; set; } = 100;

    /// <summary>
    /// Gets or sets the rate in percent of the damage against dark wizards.
    /// </summary>
    public int ToDarkWizard { get; set; } = 100;

    /// <summary>
    /// Gets or sets the rate in percent of the damage against dark knights.
    /// </summary>
    public int ToDarkKnight { get; set; } = 100;

    /// <summary>
    /// Gets or sets the rate in percent of the damage against fairy elves.
    /// </summary>
    public int ToFairyElf { get; set; } = 100;

    /// <summary>
    /// Gets or sets the rate in percent of the damage against magic gladiators.
    /// </summary>
    public int ToMagicGladiator { get; set; } = 100;

    /// <summary>
    /// Gets or sets the rate in percent of the damage against dark lords.
    /// </summary>
    public int ToDarkLord { get; set; } = 100;

    /// <summary>
    /// Gets or sets the rate in percent of the damage against summoners.
    /// </summary>
    public int ToSummoner { get; set; } = 100;

    /// <summary>
    /// Gets or sets the rate in percent of the damage against rage fighters.
    /// </summary>
    public int ToRageFighter { get; set; } = 100;

    /// <summary>
    /// Gets the rate in percent of the damage against the class.
    /// </summary>
    /// <param name="target">The class which is attacked.</param>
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
