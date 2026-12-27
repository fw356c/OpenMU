// <copyright file="AddWingOptionCountsPlugInBase.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Updates;

using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.Persistence.Initialization.VersionSeasonSix;

/// <summary>
/// This update adds the tables which decide how many "excellent" wing options the wings of the second and third level get
/// from the chaos machine, see <see cref="WingOptionCounts"/>.
/// </summary>
public abstract class AddWingOptionCountsPlugInBase : UpdatePlugInBase
{
    /// <inheritdoc />
    public override string Name => Properties.PlugInResources.AddWingOptionCountsPlugInBase_Name;

    /// <inheritdoc />
    public override string Description => Properties.PlugInResources.AddWingOptionCountsPlugInBase_Description;

    /// <inheritdoc />
    /// <remarks>
    /// It's mandatory, because the crafting of the third wings has no fixed chance of wing options anymore.
    /// The chances stay the same, and craftings which already have a table are not changed.
    /// </remarks>
    public override bool IsMandatory => true;

    /// <inheritdoc />
    public override DateTime CreatedAt => new(2026, 12, 27, 23, 0, 0, DateTimeKind.Utc);

    /// <inheritdoc />
    protected override ValueTask ApplyAsync(IContext context, GameConfiguration gameConfiguration)
    {
        WingOptionCounts.AddIfMissing(context, gameConfiguration);
        return ValueTask.CompletedTask;
    }
}
