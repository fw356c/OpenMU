// <copyright file="CashShopClientScriptController.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Web.AdminPanel.API;

using System.IO;
using System.Threading;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.GameLogic.CashShop;
using MUnique.OpenMU.Persistence;
using MUnique.OpenMU.PlugIns;
using MUnique.OpenMU.Web.AdminPanel.Auth;
using MUnique.OpenMU.Web.AdminPanel.Services;

/// <summary>
/// Downloads the cash shop script of the game client, which is exported from the cash shop catalog,
/// see <see cref="CashShopClientScriptWriter"/>.
/// </summary>
[Route("admin/cash-shop/client-script")]
[Authorize(Policy = AdminPolicies.Administrator)]
public class CashShopClientScriptController : Controller
{
    private readonly IDataSource<GameConfiguration> _gameConfigurationSource;

    /// <summary>
    /// Initializes a new instance of the <see cref="CashShopClientScriptController"/> class.
    /// </summary>
    /// <param name="gameConfigurationSource">The data source of the game configuration.</param>
    public CashShopClientScriptController(IDataSource<GameConfiguration> gameConfigurationSource)
    {
        this._gameConfigurationSource = gameConfigurationSource;
    }

    /// <summary>
    /// Downloads the client script as a zip archive with the folder of the script version.
    /// </summary>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The zip archive, or <see cref="NotFoundResult"/> if the cash shop isn't configured.</returns>
    [HttpGet]
    public async Task<IActionResult> DownloadAsync(CancellationToken cancellationToken)
    {
        var gameConfiguration = await this._gameConfigurationSource.GetOwnerAsync(cancellationToken: cancellationToken).ConfigureAwait(false);
        if (gameConfiguration.CashShopConfiguration is not { } configuration)
        {
            return this.NotFound();
        }

        var settings = gameConfiguration.PlugInConfigurations
            .FirstOrDefault(c => c.TypeId == typeof(CashShopFeaturePlugIn).GUID)?
            .GetConfiguration<CashShopSettings>(new ByDataSourceReferenceHandler(this._gameConfigurationSource)) ?? new CashShopSettings();
        var stream = new MemoryStream();
        CashShopClientScriptWriter.WriteArchive(configuration, settings, stream);
        stream.Position = 0;
        return this.File(stream, "application/zip", $"{CashShopClientScriptWriter.GetFolderName(configuration)}.zip");
    }
}
