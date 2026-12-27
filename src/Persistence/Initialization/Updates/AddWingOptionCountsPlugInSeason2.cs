// <copyright file="AddWingOptionCountsPlugInSeason2.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Updates;

using System.Runtime.InteropServices;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// This update adds the tables of the number of wing options to the wing craftings of season 2.
/// </summary>
[PlugIn]
[Display(Name = nameof(MUnique.OpenMU.Persistence.Initialization.Properties.PlugInResources.AddWingOptionCountsPlugInBase_Name), Description = nameof(MUnique.OpenMU.Persistence.Initialization.Properties.PlugInResources.AddWingOptionCountsPlugInBase_Description), ResourceType = typeof(MUnique.OpenMU.Persistence.Initialization.Properties.PlugInResources))]
[Guid("F00CD864-D41D-4901-917C-BCDFDA5FE0A7")]
public class AddWingOptionCountsPlugInSeason2 : AddWingOptionCountsPlugInBase
{
    /// <inheritdoc />
    public override string DataInitializationKey => VersionSeason2.DataInitialization.Id;
}
