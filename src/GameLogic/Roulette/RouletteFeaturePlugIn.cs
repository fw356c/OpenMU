// <copyright file="RouletteFeaturePlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.Roulette;

using System.Runtime.InteropServices;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// The roulette: a spin costs a coin and gives a random prize.
/// </summary>
[PlugIn]
[Display(Name = nameof(PlugInResources.RouletteFeaturePlugIn_Name), Description = nameof(PlugInResources.RouletteFeaturePlugIn_Description), ResourceType = typeof(PlugInResources))]
[Guid("B83E5D21-6F49-4A07-9C12-4D7A2E8F5B63")]
public class RouletteFeaturePlugIn : IFeaturePlugIn, ISupportCustomConfiguration<RouletteConfiguration>, ISupportDefaultCustomConfiguration
{
    /// <inheritdoc/>
    public RouletteConfiguration? Configuration { get; set; }

    /// <inheritdoc />
    public object CreateDefaultConfig() => new RouletteConfiguration();
}
