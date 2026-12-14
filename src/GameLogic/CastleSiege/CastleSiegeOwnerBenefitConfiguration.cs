// <copyright file="CastleSiegeOwnerBenefitConfiguration.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.CastleSiege;

/// <summary>
/// The configuration of the <see cref="CastleSiegeOwnerBenefitPlugIn"/>.
/// </summary>
public class CastleSiegeOwnerBenefitConfiguration
{
    /// <summary>
    /// Gets or sets the additional experience of killed monsters in percent. 0 disables it.
    /// </summary>
    public int ExperienceBonusPercentage { get; set; }

    /// <summary>
    /// Gets or sets the additional item drop rate in percent. 0 disables it.
    /// </summary>
    public int ItemDropBonusPercentage { get; set; }

    /// <summary>
    /// Gets or sets the additional success rate of the chaos machine mixes in percentage points. 0 disables it.
    /// Like any crafting bonus, it doesn't change mixes which always succeed or always fail.
    /// </summary>
    public int CraftingBonusPercentage { get; set; }

    /// <summary>
    /// Gets or sets the interval in seconds, in which the membership of the players in the alliance of the castle owner is checked.
    /// </summary>
    public int CheckIntervalSeconds { get; set; } = 30;
}
