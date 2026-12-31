// <copyright file="UpdateSeason2MissingStatsPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Updates;

using System.Reflection;
using System.Runtime.InteropServices;
using MUnique.OpenMU.AttributeSystem;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.GameLogic.Attributes;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// Adds the stat attributes which a Season 2 database doesn't have yet, because they were added to <see cref="Stats"/>
/// after it was created, e.g. the last day of the daily reward.
/// </summary>
[PlugIn]
[Display(Name = PlugInName, Description = PlugInDescription)]
[Guid("C5E0B7D4-1A93-4F68-8D2C-6B4F9A17E350")]
public class UpdateSeason2MissingStatsPlugIn : UpdatePlugInBase
{
    /// <summary>
    /// The plug-in name.
    /// </summary>
    internal const string PlugInName = "Update Season 2: missing stat attributes";

    /// <summary>
    /// The plug-in description.
    /// </summary>
    internal const string PlugInDescription = "This update adds the stat attributes of newer features, e.g. of the daily reward, to databases which were created before them.";

    /// <inheritdoc />
    public override string Name => PlugInName;

    /// <inheritdoc />
    public override string Description => PlugInDescription;

    /// <inheritdoc />
    public override string DataInitializationKey => VersionSeason2.DataInitialization.Id;

    /// <inheritdoc />
    public override bool IsMandatory => true;

    /// <inheritdoc />
    public override DateTime CreatedAt => new(2026, 12, 30, 20, 0, 0, DateTimeKind.Utc);

    /// <summary>
    /// Adds the missing stat attributes.
    /// </summary>
    /// <param name="context">The persistence context.</param>
    /// <param name="gameConfiguration">The game configuration.</param>
    internal void AddMissingStats(IContext context, GameConfiguration gameConfiguration)
    {
        var stats = typeof(Stats)
            .GetProperties(BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly)
            .Select(p => p.GetValue(null))
            .OfType<AttributeDefinition>();
        foreach (var stat in stats)
        {
            this.AddStatIfNotExists(context, gameConfiguration, stat);
        }
    }

    /// <inheritdoc />
    protected override ValueTask ApplyAsync(IContext context, GameConfiguration gameConfiguration)
    {
        this.AddMissingStats(context, gameConfiguration);
        return ValueTask.CompletedTask;
    }
}
