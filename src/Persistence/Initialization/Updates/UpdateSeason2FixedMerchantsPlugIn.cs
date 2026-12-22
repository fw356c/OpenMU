// <copyright file="UpdateSeason2FixedMerchantsPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Updates;

using System.Runtime.InteropServices;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// Lets Harold, the merchant of the items of the magic gladiator, sit in the bar of Lorencia of a Season 2 database all
/// the time, as the imported MonsterSetBase file puts him: his spawns had kept the wandering trigger of other versions,
/// so that he appeared only now and then, somewhere else. The other wandering merchants keep wandering.
/// </summary>
[PlugIn]
[Display(Name = nameof(MUnique.OpenMU.Persistence.Initialization.Properties.PlugInResources.UpdateSeason2FixedMerchantsPlugIn_Name), Description = nameof(MUnique.OpenMU.Persistence.Initialization.Properties.PlugInResources.UpdateSeason2FixedMerchantsPlugIn_Description), ResourceType = typeof(MUnique.OpenMU.Persistence.Initialization.Properties.PlugInResources))]
[Guid("A3D72E5B-91C4-4F08-B6E1-2C5F8A9D7E34")]
public class UpdateSeason2FixedMerchantsPlugIn : UpdatePlugInBase
{
    /// <summary>
    /// The plug-in name.
    /// </summary>
    internal const string PlugInName = "Update Season 2 fixed merchants";

    /// <summary>
    /// The number of Harold, the wandering merchant who sells the items of the magic gladiator.
    /// </summary>
    internal const short HaroldNumber = 250;

    /// <summary>
    /// The plug-in description.
    /// </summary>
    internal const string PlugInDescription = "This update lets Harold, the merchant of the magic gladiator's items, sit in the bar of Lorencia all the time, instead of appearing only now and then; the other wandering merchants keep wandering.";

    /// <inheritdoc />
    public override string Name => PlugInName;

    /// <inheritdoc />
    public override string Description => PlugInDescription;

    /// <inheritdoc />
    public override string DataInitializationKey => VersionSeason2.DataInitialization.Id;

    /// <inheritdoc />
    public override bool IsMandatory => true;

    /// <inheritdoc />
    public override DateTime CreatedAt => new(2026, 12, 22, 15, 0, 0, DateTimeKind.Utc);

    /// <summary>
    /// Makes the wandering spawns of Harold automatic.
    /// </summary>
    /// <param name="gameConfiguration">The game configuration.</param>
    internal static void FixMerchants(GameConfiguration gameConfiguration)
    {
        foreach (var spawn in gameConfiguration.Maps.SelectMany(m => m.MonsterSpawns).Where(s => s.SpawnTrigger == SpawnTrigger.Wandering && s.MonsterDefinition?.Number == HaroldNumber))
        {
            spawn.SpawnTrigger = SpawnTrigger.Automatic;
        }
    }

    /// <inheritdoc />
    protected override ValueTask ApplyAsync(IContext context, GameConfiguration gameConfiguration)
    {
        FixMerchants(gameConfiguration);
        return ValueTask.CompletedTask;
    }
}
