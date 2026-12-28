// <copyright file="DuelArenaFeaturePlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlugIns;

using System.Runtime.InteropServices;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// When active, the duels take place in the duel arena, as configured in the <see cref="DuelConfiguration"/>.
/// Otherwise, the players fight where they are, like in the early seasons.
/// </summary>
[PlugIn]
[Display(Name = nameof(PlugInResources.DuelArenaFeaturePlugIn_Name), Description = nameof(PlugInResources.DuelArenaFeaturePlugIn_Description), ResourceType = typeof(PlugInResources))]
[Guid("B7D3E1C4-62AF-4D0B-9E58-1C94F7A2D630")]
public class DuelArenaFeaturePlugIn : IFeaturePlugIn
{
    /// <summary>
    /// Determines whether a duel can take place in the area: the feature is active and its gates lead to active maps.
    /// </summary>
    /// <param name="gameContext">The game context.</param>
    /// <param name="area">The area.</param>
    /// <returns><c>true</c>, if the duelists are moved to the area; otherwise, they fight where they are.</returns>
    public static bool IsArenaAvailable(IGameContext gameContext, DuelArea area)
    {
        return gameContext.FeaturePlugIns.GetPlugIn<DuelArenaFeaturePlugIn>() is not null
               && area.FirstPlayerGate?.Map is { IsActive: true }
               && area.SecondPlayerGate?.Map is { IsActive: true };
    }
}
