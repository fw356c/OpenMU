// <copyright file="UpdateSeason2NightmareHealthPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Updates;

using System.Runtime.InteropServices;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.GameLogic.Attributes;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// Lowers the health of Nightmare of a Season 2 database once more, after <see cref="UpdateSeason2BossBalancePlugIn"/>.
/// </summary>
[PlugIn]
[Display(Name = PlugInName, Description = PlugInDescription)]
[Guid("B1D4F6A2-7C35-4E89-A0F3-6E2C91D7584B")]
public class UpdateSeason2NightmareHealthPlugIn : UpdatePlugInBase
{
    /// <summary>
    /// The plug-in name.
    /// </summary>
    internal const string PlugInName = "Update Season 2: less health for Nightmare";

    /// <summary>
    /// The plug-in description.
    /// </summary>
    internal const string PlugInDescription = "This update lowers the current health of Nightmare by another 30 percent.";

    /// <summary>
    /// The number of Nightmare.
    /// </summary>
    internal const short NightmareNumber = 361;

    /// <summary>
    /// The percentage of the health which Nightmare keeps.
    /// </summary>
    internal const int RemainingHealthPercentage = 70;

    /// <inheritdoc />
    public override string Name => PlugInName;

    /// <inheritdoc />
    public override string Description => PlugInDescription;

    /// <inheritdoc />
    public override string DataInitializationKey => VersionSeason2.DataInitialization.Id;

    /// <inheritdoc />
    public override bool IsMandatory => true;

    /// <inheritdoc />
    public override DateTime CreatedAt => new(2026, 12, 30, 17, 0, 0, DateTimeKind.Utc);

    /// <summary>
    /// Lowers the current health of Nightmare.
    /// </summary>
    /// <param name="gameConfiguration">The game configuration.</param>
    internal static void LowerHealth(GameConfiguration gameConfiguration)
    {
        if (gameConfiguration.Monsters.FirstOrDefault(m => m.Number == NightmareNumber)?.Attributes
                .FirstOrDefault(a => a.AttributeDefinition?.Id == Stats.MaximumHealth.Id) is { } health)
        {
            health.Value = MathF.Round(health.Value * RemainingHealthPercentage / 100);
        }
    }

    /// <inheritdoc />
    protected override ValueTask ApplyAsync(IContext context, GameConfiguration gameConfiguration)
    {
        LowerHealth(gameConfiguration);
        return ValueTask.CompletedTask;
    }
}
