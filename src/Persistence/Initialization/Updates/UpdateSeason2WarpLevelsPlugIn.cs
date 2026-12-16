// <copyright file="UpdateSeason2WarpLevelsPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Updates;

using System.Runtime.InteropServices;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// Sets the levels of the move window of a Season 2 database: Lorencia and Noria from the first level,
/// the Valley of Loren from level 100 and Crywolf from level 300. Only warps which still have the former default
/// level change, so levels an operator set stay as they are.
/// </summary>
[PlugIn]
[Display(Name = nameof(MUnique.OpenMU.Persistence.Initialization.Properties.PlugInResources.UpdateSeason2WarpLevelsPlugIn_Name), Description = nameof(MUnique.OpenMU.Persistence.Initialization.Properties.PlugInResources.UpdateSeason2WarpLevelsPlugIn_Description), ResourceType = typeof(MUnique.OpenMU.Persistence.Initialization.Properties.PlugInResources))]
[Guid("C3A1E9F2-6B48-4D7C-9E15-2F8A0B6D4C71")]
public class UpdateSeason2WarpLevelsPlugIn : UpdatePlugInBase
{
    /// <summary>
    /// The level of the warps to the towns of the start.
    /// </summary>
    internal const int TownLevel = 1;

    /// <summary>
    /// The level of the warp to the Valley of Loren.
    /// </summary>
    internal const int ValleyOfLorenLevel = 100;

    /// <summary>
    /// The level of the warp to Crywolf.
    /// </summary>
    internal const int CrywolfLevel = 300;

    /// <summary>
    /// The plug-in name.
    /// </summary>
    internal const string PlugInName = "Update Season 2 warp levels";

    /// <summary>
    /// The plug-in description.
    /// </summary>
    internal const string PlugInDescription = "This update lets Lorencia and Noria be warped to from level 1, the Valley of Loren from level 100 and Crywolf from level 300.";

    /// <summary>
    /// The level the warps had before.
    /// </summary>
    private const int FormerLevel = 10;

    private const ushort ValleyOfLorenWarpIndex = 24;

    private const ushort CrywolfWarpIndex = 26;

    /// <summary>
    /// Gets the indexes of the warps to Lorencia and Noria.
    /// </summary>
    internal static IReadOnlyCollection<int> TownWarpIndexes { get; } = [2, 3];

    /// <inheritdoc />
    public override string Name => PlugInName;

    /// <inheritdoc />
    public override string Description => PlugInDescription;

    /// <inheritdoc />
    public override string DataInitializationKey => VersionSeason2.DataInitialization.Id;

    /// <inheritdoc />
    public override bool IsMandatory => true;

    /// <inheritdoc />
    public override DateTime CreatedAt => new(2026, 12, 16, 21, 0, 0, DateTimeKind.Utc);

    /// <inheritdoc />
    protected override ValueTask ApplyAsync(IContext context, GameConfiguration gameConfiguration)
    {
        foreach (var warp in gameConfiguration.WarpList.Where(w => w.LevelRequirement == FormerLevel))
        {
            if (TownWarpIndexes.Contains(warp.Index))
            {
                warp.LevelRequirement = TownLevel;
            }
            else if (warp.Index == ValleyOfLorenWarpIndex)
            {
                warp.LevelRequirement = ValleyOfLorenLevel;
            }
            else if (warp.Index == CrywolfWarpIndex)
            {
                warp.LevelRequirement = CrywolfLevel;
            }
        }

        return ValueTask.CompletedTask;
    }
}
