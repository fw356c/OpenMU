// <copyright file="MonsterSpawnReloadPostgreSqlTest.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Tests;

using System.Threading;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.ObjectPool;
using Moq;
using Npgsql;
using MUnique.OpenMU.DataModel;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.GameLogic;
using MUnique.OpenMU.GameLogic.NPC;
using MUnique.OpenMU.Interfaces;
using MUnique.OpenMU.Pathfinding;
using MUnique.OpenMU.Persistence.EntityFramework;
using MUnique.OpenMU.Persistence.EntityFramework.Json;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// Tests the reload of the monster spawns with a PostgreSQL database and a running map.
/// Set <c>OPENMU_TEST_POSTGRES</c> to the connection string of a disposable PostgreSQL server, with a user which
/// may create databases, to run it. It creates a database with a unique name and drops it afterwards.
/// </summary>
[TestFixture]
[NonParallelizable]
internal class MonsterSpawnReloadPostgreSqlTest
{
    private readonly string _databaseName = "openmu_spawn_reload_" + Guid.NewGuid().ToString("N");
    private IDisposable? _connectionSettings;
    private PersistenceContextProvider _contextProvider = null!;
    private ConfigurationChangeMediator _mediator = null!;

    /// <summary>
    /// Creates the database with the data of version 0.75.
    /// </summary>
    [OneTimeSetUp]
    public async Task CreateDatabaseAsync()
    {
        var connectionString = Environment.GetEnvironmentVariable("OPENMU_TEST_POSTGRES");
        if (string.IsNullOrEmpty(connectionString))
        {
            Assert.Ignore("Set OPENMU_TEST_POSTGRES to run the PostgreSQL tests of the monster spawn reload.");
        }

        var server = new NpgsqlConnectionStringBuilder(connectionString);
        var databaseConnection = $"Server={server.Host};Port={server.Port};User Id={server.Username};Password={server.Password};Database={this._databaseName};Command Timeout=120;";
        this._connectionSettings = ConnectionConfigurator.UseTemporarily(new OneDatabaseSettingProvider(databaseConnection));
        if (!JsonConverterRegistry.Converters.OfType<LocalizedStringJsonConverter>().Any())
        {
            JsonConverterRegistry.RegisterConverter(new LocalizedStringJsonConverter());
        }

        if (!JsonConverterRegistry.Converters.OfType<BinaryAsHexJsonConverter>().Any())
        {
            JsonConverterRegistry.RegisterConverter(new BinaryAsHexJsonConverter());
        }

        var setupProvider = new PersistenceContextProvider(new NullLoggerFactory(), null);
        await setupProvider.ApplyAllPendingUpdatesAsync().ConfigureAwait(false);
        await new Version075.DataInitialization(setupProvider, new NullLoggerFactory()).CreateInitialDataAsync(1, false).ConfigureAwait(false);

        this._mediator = new ConfigurationChangeMediator();
        PersistenceContextProvider? provider = null;
        var listener = new ConfigurationChangeListener(new Lazy<IPersistenceContextProvider>(() => provider!), new MediatorPublisher(this._mediator));
        provider = new PersistenceContextProvider(new NullLoggerFactory(), listener);
        this._contextProvider = provider;
    }

    /// <summary>
    /// Drops the database and brings back the previous connection settings.
    /// </summary>
    [OneTimeTearDown]
    public async Task DropDatabaseAsync()
    {
        if (this._connectionSettings is null)
        {
            return;
        }

        try
        {
            await using var context = new EntityDataContext();
            await context.Database.EnsureDeletedAsync().ConfigureAwait(false);
        }
        finally
        {
            this._connectionSettings.Dispose();
        }
    }

    /// <summary>
    /// Tests that changed, new and removed spots of the database show up on the running map, and that the
    /// monsters of the other spots stay the same.
    /// </summary>
    [Test]
    public async Task ReloadsOnlyTheChangedSpotsAsync()
    {
        using var configurationContext = this._contextProvider.CreateNewConfigurationContext();
        var configuration = (await configurationContext.GetAsync<GameConfiguration>().ConfigureAwait(false)).Single();
        var definition = configuration.Maps.First(map => map.Number == 0);
        var spots = definition.MonsterSpawns
            .Where(area => area.SpawnTrigger == SpawnTrigger.Automatic && area.MonsterDefinition?.ObjectKind == NpcObjectKind.Monster && area.Quantity > 0)
            .Take(3)
            .ToList();
        var (changed, removed, untouched) = (spots[0], spots[1], spots[2]);
        var changedId = changed.GetId();
        var removedId = removed.GetId();
        var map = await this.CreateRunningMapAsync(configuration, definition).ConfigureAwait(false);
        var untouchedMonsters = GetNpcs(map, untouched.GetId());
        var countBefore = GetNpcs(map).Count;
        var changedBefore = changed.Quantity;

        Assert.That(await this._contextProvider.ReloadAsync(ConfigurationReloadScope.MonsterSpawns).ConfigureAwait(false), Is.EqualTo(0), "nothing changed");
        Assert.That(GetNpcs(map), Has.Count.EqualTo(countBefore));

        var newId = Guid.NewGuid();
        await using (var context = new EntityDataContext())
        {
            await context.Database.ExecuteSqlRawAsync($"""
                INSERT INTO config."MonsterSpawnArea" SELECT (jsonb_populate_record(area, jsonb_build_object('Id', '{newId}', 'Quantity', 4))).* FROM config."MonsterSpawnArea" area WHERE "Id" = '{changedId}';
                UPDATE config."MonsterSpawnArea" SET "Quantity" = "Quantity" + 5 WHERE "Id" = '{changedId}';
                DELETE FROM config."MonsterSpawnArea" WHERE "Id" = '{removedId}';
                """.Replace("{", "{{").Replace("}", "}}")).ConfigureAwait(false);
        }

        Assert.That(await this._contextProvider.ReloadAsync(ConfigurationReloadScope.MonsterSpawns).ConfigureAwait(false), Is.EqualTo(3));
        Assert.Multiple(() =>
        {
            Assert.That(GetNpcs(map, newId), Has.Count.EqualTo(4), "new spot");
            Assert.That(GetNpcs(map, changedId), Has.Count.EqualTo(changedBefore + 5), "changed spot");
            Assert.That(GetNpcs(map, removedId), Is.Empty, "removed spot");
            Assert.That(GetNpcs(map, untouched.GetId()), Is.EquivalentTo(untouchedMonsters), "untouched spot");
            Assert.That(definition.MonsterSpawns.Any(area => area.GetId() == newId), Is.True);
            Assert.That(definition.MonsterSpawns.Any(area => area.GetId() == removedId), Is.False);
        });

        // A second change of the new spot reaches it as well.
        await using (var context = new EntityDataContext())
        {
            await context.Database.ExecuteSqlRawAsync($"""UPDATE config."MonsterSpawnArea" SET "Quantity" = 2 WHERE "Id" = '{newId}'""").ConfigureAwait(false);
        }

        Assert.That(await this._contextProvider.ReloadAsync(ConfigurationReloadScope.MonsterSpawns).ConfigureAwait(false), Is.EqualTo(1));
        Assert.That(GetNpcs(map, newId), Has.Count.EqualTo(2));
    }

    /// <summary>
    /// Tests that a spot which is created and then changed in an editor, like the admin panel, spawns both times.
    /// </summary>
    [Test]
    public async Task SpotOfAnEditorFollowsItsLaterChangesAsync()
    {
        using var configurationContext = this._contextProvider.CreateNewConfigurationContext();
        var configuration = (await configurationContext.GetAsync<GameConfiguration>().ConfigureAwait(false)).Single();
        var definition = configuration.Maps.First(map => map.Number == 2);
        var map = await this.CreateRunningMapAsync(configuration, definition).ConfigureAwait(false);

        using var editor = this._contextProvider.CreateNewContext();
        var edited = (await editor.GetAsync<GameConfiguration>().ConfigureAwait(false)).Single();
        var editedMap = edited.Maps.First(m => m.Number == 2);
        var pattern = editedMap.MonsterSpawns.First(area => area.MonsterDefinition?.ObjectKind == NpcObjectKind.Monster);
        var spot = editor.CreateNew<MonsterSpawnArea>();
        spot.GameMap = editedMap;
        spot.MonsterDefinition = pattern.MonsterDefinition;
        (spot.X1, spot.Y1, spot.X2, spot.Y2) = (pattern.X1, pattern.Y1, pattern.X2, pattern.Y2);
        spot.Quantity = 3;
        editedMap.MonsterSpawns.Add(spot);
        await editor.SaveChangesAsync().ConfigureAwait(false);
        Assert.That(GetNpcs(map, spot.GetId()), Has.Count.EqualTo(3));

        spot.Quantity = 6;
        await editor.SaveChangesAsync().ConfigureAwait(false);
        Assert.That(GetNpcs(map, spot.GetId()), Has.Count.EqualTo(6));
    }

    /// <summary>
    /// Tests that a spot which is created in the game spawns at once and is in the database, until it's deleted.
    /// </summary>
    [Test]
    public async Task SpotOfTheGameIsSavedAndDeletedAsync()
    {
        using var configurationContext = this._contextProvider.CreateNewConfigurationContext();
        var configuration = (await configurationContext.GetAsync<GameConfiguration>().ConfigureAwait(false)).Single();
        var definition = configuration.Maps.First(map => map.Number == 3);
        var map = await this.CreateRunningMapAsync(configuration, definition).ConfigureAwait(false);
        var pattern = definition.MonsterSpawns.First(area => area.MonsterDefinition?.ObjectKind == NpcObjectKind.Monster);
        var countBefore = GetNpcs(map).Count;
        var spotsBefore = definition.MonsterSpawns.ToList();

        var added = await this._contextProvider.AddSpawnAreaAsync(new MonsterSpawnArea
        {
            GameMap = definition,
            MonsterDefinition = pattern.MonsterDefinition,
            SpawnTrigger = SpawnTrigger.Automatic,
            Quantity = 5,
            X1 = pattern.X1,
            Y1 = pattern.Y1,
            X2 = pattern.X2,
            Y2 = pattern.Y2,
            IsConfinedToArea = true,
        }).ConfigureAwait(false);

        var spot = definition.MonsterSpawns.Except(spotsBefore).Single();
        Assert.Multiple(() =>
        {
            Assert.That(added, Is.True);
            Assert.That(spot.IsConfinedToArea, Is.True);
            Assert.That(GetNpcs(map, spot.GetId()), Has.Count.EqualTo(5));
            Assert.That(GetNpcs(map), Has.Count.EqualTo(countBefore + 5));
        });
        Assert.That(await this.CountSavedAsync(spot.GetId()).ConfigureAwait(false), Is.EqualTo(1));

        Assert.That(await this._contextProvider.RemoveSpawnAreaAsync(spot).ConfigureAwait(false), Is.True);
        Assert.That(GetNpcs(map), Has.Count.EqualTo(countBefore));
        Assert.That(definition.MonsterSpawns, Is.EquivalentTo(spotsBefore));
        Assert.That(await this.CountSavedAsync(spot.GetId()).ConfigureAwait(false), Is.Zero);
    }

    private static IList<NonPlayerCharacter> GetNpcs(GameMap map, Guid? spawnAreaId = null)
        => map.GetNpcsInRange(new Point(128, 128), 256)
            .Where(npc => spawnAreaId is null || npc.SpawnArea.GetId() == spawnAreaId)
            .ToArray();

    private async Task<int> CountSavedAsync(Guid spawnAreaId)
    {
        using var context = this._contextProvider.CreateNewContext();
        var configuration = (await context.GetAsync<GameConfiguration>().ConfigureAwait(false)).Single();
        return configuration.Maps.SelectMany(map => map.MonsterSpawns).Count(area => area.GetId() == spawnAreaId && area is { Quantity: 5, IsConfinedToArea: true });
    }

    private async Task<GameMap> CreateRunningMapAsync(GameConfiguration configuration, GameMapDefinition definition)
    {
        var initializer = new MapInitializer(configuration, new NullLogger<MapInitializer>(), NullDropGenerator.Instance, this._mediator)
        {
            PlugInManager = new PlugInManager(null, new NullLoggerFactory(), null, null),
            PathFinderPool = new Mock<IObjectPool<PathFinder>>().Object,
        };
        var map = initializer.CreateGameMap(definition);
        await initializer.InitializeStateAsync(map).ConfigureAwait(false);
        return map;
    }

    /// <summary>
    /// Passes the changes on to the game logic, as the host does.
    /// </summary>
    private sealed class MediatorPublisher(ConfigurationChangeMediator mediator) : IConfigurationChangePublisher
    {
        /// <inheritdoc />
        public Task ConfigurationChangedAsync(Type type, Guid id, object configuration) => mediator.HandleConfigurationChangedAsync(type, id, configuration).AsTask();

        /// <inheritdoc />
        public Task ConfigurationAddedAsync(Type type, Guid id, object configuration) => mediator.HandleConfigurationAddedAsync(type, id, configuration).AsTask();

        /// <inheritdoc />
        public Task ConfigurationRemovedAsync(Type type, Guid id) => mediator.HandleConfigurationRemovedAsync(type, id).AsTask();
    }

    /// <summary>
    /// Gives every context the connection to the test database.
    /// </summary>
    private sealed class OneDatabaseSettingProvider : IDatabaseConnectionSettingProvider
    {
        private readonly string _connectionString;

        public OneDatabaseSettingProvider(string connectionString)
        {
            this._connectionString = connectionString;
        }

        public Task? Initialization => null;

        public Task InitializeAsync(CancellationToken cancellationToken)
            => cancellationToken.IsCancellationRequested ? Task.FromCanceled(cancellationToken) : Task.CompletedTask;

        public ConnectionSetting GetConnectionSetting<TContextType>()
            where TContextType : DbContext
            => this.GetConnectionSetting(typeof(TContextType));

        public ConnectionSetting GetConnectionSetting(Type contextType)
            => new() { ContextTypeName = contextType.FullName, ConnectionString = this._connectionString, DatabaseEngine = DatabaseEngine.Npgsql };
    }
}
