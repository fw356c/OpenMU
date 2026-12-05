// <copyright file="DataInitialization.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.VersionSeason2;

using System.Runtime.InteropServices;
using Microsoft.Extensions.Logging;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.Network.PlugIns;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// Provides initial data for Season 2, for the client version 1.02c.
/// </summary>
[Guid("6E2B8F4A-3C1D-4A57-9B0E-52D7C8A1F3B6")]
[PlugIn]
[Display(Name = nameof(PlugInResources.DataInitializationSeason2_Name), Description = nameof(PlugInResources.DataInitializationSeason2_Description), ResourceType = typeof(PlugInResources))]
public class DataInitialization : VersionSeasonSix.DataInitialization
{
    /// <summary>
    /// Initializes a new instance of the <see cref="DataInitialization" /> class.
    /// </summary>
    /// <param name="persistenceContextProvider">The persistence context provider.</param>
    /// <param name="loggerFactory">The logger factory.</param>
    public DataInitialization(IPersistenceContextProvider persistenceContextProvider, ILoggerFactory loggerFactory)
        : base(persistenceContextProvider, loggerFactory)
    {
    }

    /// <summary>
    /// Gets the identifier, by which the initialization is selected.
    /// </summary>
    public static new string Id => "season2";

    /// <inheritdoc />
    public override string Key => Id;

    /// <inheritdoc />
    public override string Caption => "1.02c - Season 2";

    /// <inheritdoc/>
    protected override IInitializer GameConfigurationInitializer => new GameConfigurationInitializer(this.Context, this.GameConfiguration);

    /// <inheritdoc />
    /// <remarks>
    /// Besides the client of Season 2, the clients of Season 6 are supported, too. The game content stays restricted
    /// to Season 2, so a Season 6 client can be used to play it until a 1.02c client is available.
    /// The connect servers are created in the order of the season, so the one of the Season 2 client listens on port 44405,
    /// the one of the Season 6 client on port 44406 and the one of the open source client on port 44407.
    /// </remarks>
    protected override void CreateGameClientDefinition()
    {
        base.CreateGameClientDefinition();

        var season2Client = this.Context.CreateNew<GameClientDefinition>();
        season2Client.SetGuid(0x102C);
        season2Client.Season = 2;
        season2Client.Episode = 0;
        season2Client.Language = ClientLanguage.English;

        // "1.02c" in the notation of the other clients, e.g. "1.04d" = "10404".
        // Still to be confirmed with the main.exe of the client.
        season2Client.Version = "10203"u8.ToArray();

        // To be replaced by the serial of the main.exe of the client; it can be changed in the admin panel, too.
        season2Client.Serial = "k1Pk2jcET48mxL3b"u8.ToArray();
        season2Client.Description = "Season 2 Client (1.02c)";
    }
}
