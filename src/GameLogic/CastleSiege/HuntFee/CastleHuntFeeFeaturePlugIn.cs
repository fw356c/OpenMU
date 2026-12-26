// <copyright file="CastleHuntFeeFeaturePlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.CastleSiege.HuntFee;

using System.Runtime.InteropServices;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// The entry fee of the Land of Trials which the guild master of the castle owner sets in the window of its guard:
/// any combination of zen, WCoin (C), WCoin (P), goblin points and items, within the limits of the configuration.
/// The zen goes to the tribute of the castle as before; the coins to the coin vault and the items to the chest of the
/// castle, which the guild master opens at the senior NPC. Without this plugin, the fee is zen only.
/// </summary>
[PlugIn]
[Display(Name = nameof(PlugInResources.CastleHuntFeeFeaturePlugIn_Name), Description = nameof(PlugInResources.CastleHuntFeeFeaturePlugIn_Description), ResourceType = typeof(PlugInResources))]
[Guid("A3F1C7D2-5B84-4E69-9C2A-7D18E4B6F053")]
public class CastleHuntFeeFeaturePlugIn : IFeaturePlugIn, ISupportCustomConfiguration<CastleHuntFeeConfiguration>, ISupportDefaultCustomConfiguration
{
    /// <inheritdoc/>
    public CastleHuntFeeConfiguration? Configuration { get; set; }

    /// <summary>
    /// Gets the configuration of the active plugin.
    /// </summary>
    /// <param name="gameContext">The game context.</param>
    /// <returns>The configuration, or <see langword="null"/>, if the plugin isn't active.</returns>
    public static CastleHuntFeeConfiguration? GetConfiguration(IGameContext gameContext)
        => gameContext.FeaturePlugIns.GetPlugIn<CastleHuntFeeFeaturePlugIn>() is { } plugIn
            ? plugIn.Configuration ??= new CastleHuntFeeConfiguration()
            : null;

    /// <inheritdoc />
    public object CreateDefaultConfig() => new CastleHuntFeeConfiguration();
}
