// <copyright file="BossFightMonster.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.Bosses;

/// <summary>
/// The rules of the fight against a boss monster.
/// </summary>
public class BossFightMonster
{
    /// <summary>
    /// Gets or sets the number of the monster.
    /// </summary>
    public short MonsterNumber { get; set; }

    /// <summary>
    /// Gets or sets the interval in which an attack of the monster hits all players around it, instead of just its target.
    /// With <see cref="TimeSpan.Zero"/>, the monster attacks only its target.
    /// </summary>
    public TimeSpan AreaAttackInterval { get; set; }

    /// <summary>
    /// Gets or sets the range around the monster in which its area attack hits.
    /// </summary>
    public byte AreaAttackRange { get; set; }
}
