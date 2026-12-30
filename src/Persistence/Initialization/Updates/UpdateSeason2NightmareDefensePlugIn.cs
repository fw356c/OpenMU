// <copyright file="UpdateSeason2NightmareDefensePlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Updates;

using System.Runtime.InteropServices;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// Gives Nightmare of a Season 2 database the defense of Kundun. It had five times as much, which is subtracted before the
/// multiplier of the skill, so a full blade knight hit it for a fifth of the damage which he does to Kundun.
/// </summary>
[PlugIn]
[Display(Name = PlugInName, Description = PlugInDescription)]
[Guid("3F8A2C61-94BD-4D07-B7E5-10C6A9F2E83D")]
public class UpdateSeason2NightmareDefensePlugIn : UpdatePlugInBase
{
    /// <summary>
    /// The plug-in name.
    /// </summary>
    internal const string PlugInName = "Update Season 2: less defense for Nightmare";

    /// <summary>
    /// The plug-in description.
    /// </summary>
    internal const string PlugInDescription = "This update lowers the defense of Nightmare from 7500 to 1500, the defense of Kundun.";

    /// <summary>
    /// The defense of Nightmare.
    /// </summary>
    internal const int Defense = 1500;

    /// <inheritdoc />
    public override string Name => PlugInName;

    /// <inheritdoc />
    public override string Description => PlugInDescription;

    /// <inheritdoc />
    public override string DataInitializationKey => VersionSeason2.DataInitialization.Id;

    /// <inheritdoc />
    public override bool IsMandatory => true;

    /// <inheritdoc />
    public override DateTime CreatedAt => new(2026, 12, 30, 18, 0, 0, DateTimeKind.Utc);

    /// <summary>
    /// Lowers the defense of Nightmare.
    /// </summary>
    /// <param name="context">The persistence context.</param>
    /// <param name="gameConfiguration">The game configuration.</param>
    internal static void LowerDefense(IContext context, GameConfiguration gameConfiguration)
        => new MonsterStatsCorrection(UpdateSeason2NightmareHealthPlugIn.NightmareNumber) { Defense = Defense }.ApplyTo(context, gameConfiguration);

    /// <inheritdoc />
    protected override ValueTask ApplyAsync(IContext context, GameConfiguration gameConfiguration)
    {
        LowerDefense(context, gameConfiguration);
        return ValueTask.CompletedTask;
    }
}
