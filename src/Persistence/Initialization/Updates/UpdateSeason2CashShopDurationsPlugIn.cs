// <copyright file="UpdateSeason2CashShopDurationsPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Updates;

using System.Runtime.InteropServices;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.Persistence.Initialization.VersionSeason2;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// Offers the VIP pass and the seals of the Season 2 cash shop with several durations, which the player chooses in the
/// buy dialog of the client: the VIP pass for 3, 7, 30 and 90 days, and the seals for 1, 7 and 30 days, see
/// <see cref="CashShopInitializer"/>.
/// </summary>
/// <remarks>
/// The packages of the VIP pass and the seals get the price options of the catalog; their prices are overwritten. The
/// price sequences of the seals of 30 minutes become the seals of 1 day, and the VIP pass for 30 days of the first
/// catalog (package 2) isn't for sale anymore; its product stays for the passes in the cash shop storages. The other
/// packages, e.g. the lucky coins, stay as they are. A database without the cash shop of the Season 2 script is left
/// alone. Running the update again changes nothing.
/// </remarks>
[PlugIn]
[Display(Name = nameof(Properties.PlugInResources.UpdateSeason2CashShopDurationsPlugIn_Name), Description = nameof(Properties.PlugInResources.UpdateSeason2CashShopDurationsPlugIn_Description), ResourceType = typeof(Properties.PlugInResources))]
[Guid("8E5B2C71-4F3A-4D9E-B1C6-2A7D90E4F315")]
public class UpdateSeason2CashShopDurationsPlugIn : UpdatePlugInBase
{
    /// <summary>
    /// The sequences of the packages which get their price options: the VIP passes and the seals.
    /// </summary>
    internal static readonly int[] PackageSequences = [1, 2, 4, 5, 6, 7, 8];

    /// <inheritdoc />
    public override string Name => Properties.PlugInResources.UpdateSeason2CashShopDurationsPlugIn_Name;

    /// <inheritdoc />
    public override string Description => Properties.PlugInResources.UpdateSeason2CashShopDurationsPlugIn_Description;

    /// <inheritdoc />
    public override string DataInitializationKey => VersionSeason2.DataInitialization.Id;

    /// <inheritdoc />
    public override bool IsMandatory => true;

    /// <inheritdoc />
    public override DateTime CreatedAt => new(2026, 12, 27, 14, 0, 0, DateTimeKind.Utc);

    /// <summary>
    /// Applies the price options of the VIP passes and the seals, and the categories and descriptions of the client
    /// script, to a cash shop of the Season 2 script.
    /// </summary>
    /// <param name="context">The context.</param>
    /// <param name="gameConfiguration">The game configuration.</param>
    internal static void ApplyDurations(IContext context, GameConfiguration gameConfiguration)
    {
        if (gameConfiguration.CashShopConfiguration is not { } configuration
            || !CashShopInitializer.UsesSeason2Script(configuration))
        {
            return;
        }

        CashShopInitializer.ApplyPackages(context, gameConfiguration, PackageSequences);
        CashShopInitializer.ApplySettings(context, gameConfiguration);
    }

    /// <inheritdoc />
    protected override ValueTask ApplyAsync(IContext context, GameConfiguration gameConfiguration)
    {
        ApplyDurations(context, gameConfiguration);
        return ValueTask.CompletedTask;
    }
}
