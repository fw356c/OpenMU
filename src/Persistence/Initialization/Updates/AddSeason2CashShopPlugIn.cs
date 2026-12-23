// <copyright file="AddSeason2CashShopPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Updates;

using System.Runtime.InteropServices;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.Persistence.Initialization.VersionSeason2;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// Opens the cash shop of a Season 2 database: VIP passes, lucky coins for the roulette, seals and the boxes of Kundun
/// for WCoin (C), see <see cref="CashShopInitializer"/>. A catalog of another client script, e.g. the one of the
/// Season 6 client which the database got from its initialization, is replaced; a catalog of the Season 2 script stays.
/// The cash shop and the delivery of the VIP pass are activated, and the categories and descriptions of the exported
/// client script are set.
/// </summary>
[PlugIn]
[Display(Name = nameof(MUnique.OpenMU.Persistence.Initialization.Properties.PlugInResources.AddSeason2CashShopPlugIn_Name), Description = nameof(MUnique.OpenMU.Persistence.Initialization.Properties.PlugInResources.AddSeason2CashShopPlugIn_Description), ResourceType = typeof(MUnique.OpenMU.Persistence.Initialization.Properties.PlugInResources))]
[Guid("6A930473-7D12-46EC-B78D-D51DCA73D8E8")]
public class AddSeason2CashShopPlugIn : UpdatePlugInBase
{
    /// <summary>
    /// The plug-in name.
    /// </summary>
    internal const string PlugInName = "Add Season 2 cash shop";

    /// <summary>
    /// The plug-in description.
    /// </summary>
    internal const string PlugInDescription = "This update opens the cash shop with VIP passes, lucky coins for the roulette, seals and the boxes of Kundun for WCoin (C), matching the client script 512.2026.001. A catalog of another client script is replaced.";

    /// <inheritdoc />
    public override string Name => PlugInName;

    /// <inheritdoc />
    public override string Description => PlugInDescription;

    /// <inheritdoc />
    public override string DataInitializationKey => VersionSeason2.DataInitialization.Id;

    /// <inheritdoc />
    public override bool IsMandatory => true;

    /// <inheritdoc />
    public override DateTime CreatedAt => new(2026, 12, 23, 10, 0, 0, DateTimeKind.Utc);

    /// <summary>
    /// Replaces a catalog of another client script by the catalog of Season 2, and applies its settings.
    /// </summary>
    /// <param name="context">The context.</param>
    /// <param name="gameConfiguration">The game configuration.</param>
    /// <returns>The task.</returns>
    internal static async ValueTask AddCashShopAsync(IContext context, GameConfiguration gameConfiguration)
    {
        if (gameConfiguration.CashShopConfiguration is { } existing && !CashShopInitializer.UsesSeason2Script(existing))
        {
            gameConfiguration.CashShopConfiguration = null;
            foreach (var package in existing.Packages.ToList())
            {
                foreach (var product in package.Products.ToList())
                {
                    await context.DeleteAsync(product).ConfigureAwait(false);
                }

                await context.DeleteAsync(package).ConfigureAwait(false);
            }

            await context.DeleteAsync(existing).ConfigureAwait(false);
        }

        new CashShopInitializer(context, gameConfiguration).Initialize();
        CashShopInitializer.ApplySettings(context, gameConfiguration);
    }

    /// <inheritdoc />
    protected override async ValueTask ApplyAsync(IContext context, GameConfiguration gameConfiguration)
    {
        await AddCashShopAsync(context, gameConfiguration).ConfigureAwait(false);
    }
}
