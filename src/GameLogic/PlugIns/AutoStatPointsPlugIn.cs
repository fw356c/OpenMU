// <copyright file="AutoStatPointsPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlugIns;

using System.Runtime.InteropServices;
using MUnique.OpenMU.GameLogic.PlugIns.ChatCommands;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// Adds the level up points to the stats which were set by the chat command /auto, after the player gained experience.
/// </summary>
[Guid("E2B7D4A8-5C19-4F63-8D0A-6B3E9F1C2A75")]
[PlugIn]
[Display(Name = nameof(PlugInResources.AutoStatPointsPlugIn_Name), Description = nameof(PlugInResources.AutoStatPointsPlugIn_Description), ResourceType = typeof(PlugInResources))]
public class AutoStatPointsPlugIn : IPlayerGainedExperiencePlugIn
{
    /// <inheritdoc />
    public ValueTask PlayerGainedExperienceAsync(Player player, int experience, IAttackable killedObject, bool isMasterExperience)
    {
        return AutoStatPoints.DistributeAsync(player);
    }
}
