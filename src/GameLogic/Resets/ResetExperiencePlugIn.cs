// <copyright file="ResetExperiencePlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.Resets;

using System.Runtime.InteropServices;
using MUnique.OpenMU.GameLogic.Attributes;
using MUnique.OpenMU.GameLogic.PlugIns;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// Changes the experience of a player by the number of its resets, e.g. 60 % from the 51st reset on, by the first tier
/// of <see cref="ResetExperienceConfiguration.Tiers"/> which contains the resets.
/// </summary>
[PlugIn]
[Display(Name = nameof(PlugInResources.ResetExperiencePlugIn_Name), Description = nameof(PlugInResources.ResetExperiencePlugIn_Description), ResourceType = typeof(PlugInResources))]
[Guid("6B0E3C1A-8D2F-4E57-9A41-3F7C2B9D5E18")]
public class ResetExperiencePlugIn : IExperienceCalculationPlugIn, ISupportCustomConfiguration<ResetExperienceConfiguration>, ISupportDefaultCustomConfiguration, IDisabledByDefault
{
    /// <inheritdoc />
    public ResetExperienceConfiguration? Configuration { get; set; }

    /// <inheritdoc />
    public ValueTask CalculateExperienceAsync(Player player, ExperienceCalculationArgs args)
    {
        if (args.IsMasterExperience || player.Attributes is not { } attributes)
        {
            return ValueTask.CompletedTask;
        }

        var resets = (int)attributes[Stats.Resets];
        var tier = (this.Configuration ??= ResetExperienceConfiguration.CreateDefault()).Tiers
            .FirstOrDefault(t => resets >= t.MinimumResets && (t.MaximumResets is not { } maximum || resets <= maximum));
        if (tier is not null)
        {
            args.Experience *= tier.ExperiencePercent / 100.0;
        }

        return ValueTask.CompletedTask;
    }

    /// <inheritdoc />
    public object CreateDefaultConfig() => ResetExperienceConfiguration.CreateDefault();
}
