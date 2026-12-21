// <copyright file="DamageRatesPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.DamageRates;

using System.Runtime.InteropServices;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// The rates of the final damage of players against players and monsters, in general, per class and per class against
/// each class (<see cref="DamageRatesConfiguration"/>), and of the reflected damage.
/// </summary>
[PlugIn]
[Display(Name = nameof(PlugInResources.DamageRatesPlugIn_Name), Description = nameof(PlugInResources.DamageRatesPlugIn_Description), ResourceType = typeof(PlugInResources))]
[Guid("E4B19C72-3A58-4D06-8F2E-7C1D5A9B0E36")]
public class DamageRatesPlugIn : IFeaturePlugIn, ISupportCustomConfiguration<DamageRatesConfiguration>, ISupportDefaultCustomConfiguration
{
    /// <inheritdoc/>
    public DamageRatesConfiguration? Configuration { get; set; }

    /// <inheritdoc />
    public object CreateDefaultConfig() => new DamageRatesConfiguration();
}
