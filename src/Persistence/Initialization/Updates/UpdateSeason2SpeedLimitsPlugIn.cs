// <copyright file="UpdateSeason2SpeedLimitsPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Updates;

using System.Runtime.InteropServices;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.GameLogic.Attributes;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// Raises the maximum of the attack speed and the magic speed of a Season 2 database from 200 to
/// <see cref="MaximumSpeed"/>, like the servers of the former main: each point of agility keeps making a character
/// faster, up to the highest agility of 32767 (a Dark Wizard's magic speed is agility / 10). The open source client
/// slows the animations down at high speeds. Only a maximum which still has the former default changes.
/// </summary>
[PlugIn]
[Display(Name = nameof(MUnique.OpenMU.Persistence.Initialization.Properties.PlugInResources.UpdateSeason2SpeedLimitsPlugIn_Name), Description = nameof(MUnique.OpenMU.Persistence.Initialization.Properties.PlugInResources.UpdateSeason2SpeedLimitsPlugIn_Description), ResourceType = typeof(MUnique.OpenMU.Persistence.Initialization.Properties.PlugInResources))]
[Guid("5E0B7C2A-3F91-4D6E-A8B4-71C2D9E0F513")]
public class UpdateSeason2SpeedLimitsPlugIn : UpdatePlugInBase
{
    /// <summary>
    /// The maximum of the attack speed and the magic speed.
    /// </summary>
    internal const float MaximumSpeed = 3300;

    /// <summary>
    /// The plug-in name.
    /// </summary>
    internal const string PlugInName = "Update Season 2 speed limits";

    /// <summary>
    /// The plug-in description.
    /// </summary>
    internal const string PlugInDescription = "This update raises the maximum of the attack speed and the magic speed from 200 to 3300, so that agility keeps making characters faster.";

    /// <summary>
    /// The maximum the speeds had before.
    /// </summary>
    private const float FormerMaximum = 200;

    /// <inheritdoc />
    public override string Name => PlugInName;

    /// <inheritdoc />
    public override string Description => PlugInDescription;

    /// <inheritdoc />
    public override string DataInitializationKey => VersionSeason2.DataInitialization.Id;

    /// <inheritdoc />
    public override bool IsMandatory => true;

    /// <inheritdoc />
    public override DateTime CreatedAt => new(2026, 12, 18, 22, 0, 0, DateTimeKind.Utc);

    /// <summary>
    /// Raises the maximum of the attack speed and the magic speed, if it still has the former default.
    /// </summary>
    /// <param name="gameConfiguration">The game configuration.</param>
    internal static void RaiseSpeedLimits(GameConfiguration gameConfiguration)
    {
        foreach (var attribute in gameConfiguration.Attributes.Where(a => a == Stats.AttackSpeed || a == Stats.MagicSpeed))
        {
            if (attribute.MaximumValue is FormerMaximum)
            {
                attribute.MaximumValue = MaximumSpeed;
            }
        }
    }

    /// <inheritdoc />
    protected override ValueTask ApplyAsync(IContext context, GameConfiguration gameConfiguration)
    {
        RaiseSpeedLimits(gameConfiguration);
        return ValueTask.CompletedTask;
    }
}
