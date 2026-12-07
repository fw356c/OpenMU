// <copyright file="AutoResetPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.Resets;

using System.Runtime.InteropServices;
using MUnique.OpenMU.GameLogic.PlugIns;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// Resets the characters which turned on the automatic reset with the chat command /autoreset,
/// after they gained experience and reached the required level.
/// </summary>
[Guid("7F3C9A15-D2E8-4B60-A4C1-9E5B2D8F6A03")]
[PlugIn]
[Display(Name = nameof(PlugInResources.AutoResetPlugIn_Name), Description = nameof(PlugInResources.AutoResetPlugIn_Description), ResourceType = typeof(PlugInResources))]
public class AutoResetPlugIn : IPlayerGainedExperiencePlugIn
{
    /// <inheritdoc />
    public ValueTask PlayerGainedExperienceAsync(Player player, int experience, IAttackable killedObject, bool isMasterExperience)
    {
        return AutoReset.TryResetAsync(player);
    }
}
