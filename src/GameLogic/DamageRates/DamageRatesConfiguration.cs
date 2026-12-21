// <copyright file="DamageRatesConfiguration.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.DamageRates;

/// <summary>
/// The rates in percent which the final damage of players gets, as servers of the former main have them: in general against
/// players and monsters, per class, and per class against each class. The defaults are those of the MuAegis server.
/// </summary>
public class DamageRatesConfiguration
{
    /// <summary>
    /// Gets or sets the rate in percent of the damage of all players against players.
    /// </summary>
    public int GeneralPvpRate { get; set; } = 100;

    /// <summary>
    /// Gets or sets the rate in percent of the damage of all players against monsters.
    /// </summary>
    public int GeneralPvmRate { get; set; } = 100;

    /// <summary>
    /// Gets or sets the rate in percent of the reflected damage which a player reflects to a player.
    /// </summary>
    public int ReflectPvpRate { get; set; } = 30;

    /// <summary>
    /// Gets or sets the rate in percent of the reflected damage which a player reflects to a monster.
    /// </summary>
    public int ReflectPvmRate { get; set; } = 100;

    /// <summary>
    /// Gets or sets the rates of each class.
    /// </summary>
    public IList<ClassDamageRates> Classes { get; set; } = CreateDefaultClasses();

    /// <summary>
    /// Gets or sets the rates of the power of buffs which players get from other players, by their class.
    /// </summary>
    public IList<BuffRates> Buffs { get; set; } = CreateDefaultBuffs();

    /// <summary>
    /// Gets the family of the class with the number.
    /// </summary>
    /// <param name="classNumber">The number of the character class.</param>
    /// <returns>The family; <c>null</c> for an unknown class.</returns>
    public static ClassFamily? FamilyOf(int classNumber)
    {
        var family = classNumber / 4;
        return family is >= (int)ClassFamily.DarkWizard and <= (int)ClassFamily.RageFighter ? (ClassFamily)family : null;
    }

    /// <summary>
    /// Creates the rates of the MuAegis server.
    /// </summary>
    /// <returns>The rates of each class.</returns>
    public static IList<ClassDamageRates> CreateDefaultClasses() =>
    [
        new() { Class = ClassFamily.DarkWizard, PvmRate = 120, PvpRate = 90, ToDarkWizard = 500, ToDarkKnight = 700, ToFairyElf = 280, ToMagicGladiator = 300, ToDarkLord = 445, ToSummoner = 320, ToRageFighter = 350 },
        new() { Class = ClassFamily.DarkKnight, PvmRate = 100, PvpRate = 100, ToDarkWizard = 100, ToDarkKnight = 140, ToFairyElf = 70, ToMagicGladiator = 60, ToDarkLord = 73, ToSummoner = 200, ToRageFighter = 185 },
        new() { Class = ClassFamily.FairyElf, PvmRate = 120, PvpRate = 100, ToDarkWizard = 400, ToDarkKnight = 490, ToFairyElf = 130, ToMagicGladiator = 180, ToDarkLord = 320, ToSummoner = 100, ToRageFighter = 250 },
        new() { Class = ClassFamily.MagicGladiator, PvmRate = 100, PvpRate = 100, ToDarkWizard = 440, ToDarkKnight = 465, ToFairyElf = 195, ToMagicGladiator = 195, ToDarkLord = 255, ToSummoner = 200, ToRageFighter = 180 },
        new() { Class = ClassFamily.DarkLord, PvmRate = 55, PvpRate = 100, ToDarkWizard = 165, ToDarkKnight = 188, ToFairyElf = 90, ToMagicGladiator = 86, ToDarkLord = 96, ToSummoner = 190, ToRageFighter = 48 },
        new() { Class = ClassFamily.Summoner, PvmRate = 80, PvpRate = 80, ToDarkWizard = 200, ToDarkKnight = 120, ToFairyElf = 100, ToMagicGladiator = 50, ToDarkLord = 215, ToSummoner = 100, ToRageFighter = 100 },
        new() { Class = ClassFamily.RageFighter, PvmRate = 105, PvpRate = 80, ToDarkWizard = 37, ToDarkKnight = 53, ToFairyElf = 32, ToMagicGladiator = 35, ToDarkLord = 40, ToSummoner = 34, ToRageFighter = 35 },
    ];

    /// <summary>
    /// Creates the rates of the buffs of the MuAegis server: the greater damage and the greater defense of the elf, the soul
    /// barrier of the dark wizard and the swell life of the dark knight give the other classes less.
    /// </summary>
    /// <returns>The rates of the buffs.</returns>
    public static IList<BuffRates> CreateDefaultBuffs() =>
    [
        new() { Effect = 1, ToDarkWizard = 40, ToDarkKnight = 40, ToFairyElf = 100, ToMagicGladiator = 40, ToDarkLord = 40, ToSummoner = 40, ToRageFighter = 100 },
        new() { Effect = 2, ToDarkWizard = 30, ToDarkKnight = 30, ToFairyElf = 90, ToMagicGladiator = 30, ToDarkLord = 30, ToSummoner = 30, ToRageFighter = 100 },
        new() { Effect = 4, ToDarkWizard = 100, ToDarkKnight = 10, ToFairyElf = 10, ToMagicGladiator = 10, ToDarkLord = 10, ToSummoner = 10, ToRageFighter = 10 },
        new() { Effect = 130, ToDarkWizard = 30, ToDarkKnight = 70, ToFairyElf = 30, ToMagicGladiator = 30, ToDarkLord = 30, ToSummoner = 30, ToRageFighter = 100 },
    ];

    /// <summary>
    /// Gets the rate of the power of a buff for a player of the class.
    /// </summary>
    /// <param name="effect">The number of the magic effect of the buff.</param>
    /// <param name="targetClass">The number of the class of the player who gets the buff.</param>
    /// <returns>The rate, e.g. 0.4 for 40%; 1 if the buff has no rates.</returns>
    public float BuffRateFor(short effect, int targetClass)
    {
        if (FamilyOf(targetClass) is { } family && this.Buffs.FirstOrDefault(b => b.Effect == effect) is { } rates)
        {
            return rates.RateTo(family) / 100f;
        }

        return 1f;
    }

    /// <summary>
    /// Applies the rates to the damage of a player.
    /// </summary>
    /// <param name="damage">The damage.</param>
    /// <param name="attackerClass">The number of the class of the attacking player.</param>
    /// <param name="defenderClass">The number of the class of the attacked player; <c>null</c> for a monster.</param>
    /// <returns>The damage with the rates.</returns>
    public int Apply(int damage, int attackerClass, int? defenderClass)
    {
        double rate = defenderClass is null ? this.GeneralPvmRate : this.GeneralPvpRate;
        if (FamilyOf(attackerClass) is { } attacker && this.Classes.FirstOrDefault(c => c.Class == attacker) is { } rates)
        {
            if (defenderClass is null)
            {
                rate = rate * rates.PvmRate / 100.0;
            }
            else
            {
                rate = rate * rates.PvpRate / 100.0;
                if (FamilyOf(defenderClass.Value) is { } defender)
                {
                    rate = rate * rates.RateTo(defender) / 100.0;
                }
            }
        }

        return (int)Math.Min(damage * rate / 100.0, int.MaxValue);
    }
}
