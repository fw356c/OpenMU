// <copyright file="BossFightConfiguration.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.Bosses;

/// <summary>
/// The configuration of the boss fights.
/// </summary>
public class BossFightConfiguration
{
    /// <summary>
    /// Gets or sets the boss monsters. Their drop goes to the party (or the player without one) which dealt the most damage.
    /// </summary>
    public IList<BossFightMonster> Monsters { get; set; } = CreateDefaultMonsters();

    /// <summary>
    /// Gets or sets the highest damage of a hit of a boss which counts for the wear of the armor.
    /// </summary>
    /// <remarks>The wear grows with the damage, so without a limit, a fight against a strong boss would break the armor.</remarks>
    public float MaximumArmorWearDamage { get; set; } = 10000;

    /// <summary>
    /// Gets or sets the highest damage of a hit of a boss which counts for the wear of the pet.
    /// </summary>
    /// <remarks>Without a limit, a single hit of a strong boss would destroy an imp, a guardian angel or a dinorant.</remarks>
    public float MaximumPetWearDamage { get; set; } = 30;

    /// <summary>
    /// Creates the default boss monsters: Kundun, Erohim and Nightmare with an area attack, Balgass, the dragon and wizard of the invasions
    /// and the stronger golden monsters without one.
    /// </summary>
    /// <returns>The default boss monsters.</returns>
    public static IList<BossFightMonster> CreateDefaultMonsters() =>
    [
        new() { MonsterNumber = 275, AreaAttackInterval = TimeSpan.FromSeconds(6), AreaAttackRange = 8 }, // Kundun
        new() { MonsterNumber = 295, AreaAttackInterval = TimeSpan.FromSeconds(6), AreaAttackRange = 8 }, // Erohim
        new() { MonsterNumber = 361, AreaAttackInterval = TimeSpan.FromSeconds(6), AreaAttackRange = 8 }, // Nightmare
        new() { MonsterNumber = 349 }, // Balgass, who has area skills in the crywolf event
        new() { MonsterNumber = 44 }, // Red Dragon
        new() { MonsterNumber = 135 }, // White Wizard
        new() { MonsterNumber = 53 }, // Golden Titan
        new() { MonsterNumber = 79 }, // Golden Dragon
        new() { MonsterNumber = 80 }, // Golden Lizard King
        new() { MonsterNumber = 82 }, // Golden Tantallos
        new() { MonsterNumber = 54 }, // Golden Soldier
        new() { MonsterNumber = 81 }, // Golden Vepar
        new() { MonsterNumber = 83 }, // Golden Wheel
    ];
}
