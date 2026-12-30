// <copyright file="VipExtensionPostgreSqlTest.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Tests;

using System.Threading;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Npgsql;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.DataModel.Entities;
using MUnique.OpenMU.GameLogic.Attributes;
using MUnique.OpenMU.Interfaces;
using MUnique.OpenMU.Persistence.EntityFramework;
using MUnique.OpenMU.Persistence.EntityFramework.Json;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// Tests the timestamps of an account with a PostgreSQL database which runs in the time zone of Brazil: a VIP status
/// which was loaded and extended couldn't be saved, and with it nothing else of the session.
/// Set <c>OPENMU_TEST_POSTGRES</c> to the connection string of a disposable PostgreSQL server, with a user which
/// may create databases, to run it. It creates a database with a unique name and drops it afterwards.
/// </summary>
[TestFixture]
[NonParallelizable]
internal class VipExtensionPostgreSqlTest
{
    private const string LoginName = "viptest";

    private readonly string _databaseName = "openmu_vip_extension_" + Guid.NewGuid().ToString("N");
    private IDisposable? _connectionSettings;
    private PersistenceContextProvider _contextProvider = null!;
    private GameConfiguration _gameConfiguration = null!;

    /// <summary>
    /// Creates the database with all migrations and the data of version Season 6.
    /// </summary>
    [OneTimeSetUp]
    public async Task CreateDatabaseAsync()
    {
        var connectionString = Environment.GetEnvironmentVariable("OPENMU_TEST_POSTGRES");
        if (string.IsNullOrEmpty(connectionString))
        {
            Assert.Ignore("Set OPENMU_TEST_POSTGRES to run the PostgreSQL tests of the VIP extension.");
        }

        // The migrations read the role names from 'User Id=...;' and their passwords from 'Password=...;'.
        var server = new NpgsqlConnectionStringBuilder(connectionString);
        var databaseConnection = $"Server={server.Host};Port={server.Port};User Id={server.Username};Password={server.Password};Database={this._databaseName};Command Timeout=120;";
        this._connectionSettings = ConnectionConfigurator.UseTemporarily(new OneDatabaseSettingProvider(databaseConnection));

        // The host registers them as well; the account loader needs them.
        if (!JsonConverterRegistry.Converters.OfType<LocalizedStringJsonConverter>().Any())
        {
            JsonConverterRegistry.RegisterConverter(new LocalizedStringJsonConverter());
        }

        if (!JsonConverterRegistry.Converters.OfType<BinaryAsHexJsonConverter>().Any())
        {
            JsonConverterRegistry.RegisterConverter(new BinaryAsHexJsonConverter());
        }

        this._contextProvider = new PersistenceContextProvider(new NullLoggerFactory(), null);
        await this._contextProvider.ApplyAllPendingUpdatesAsync().ConfigureAwait(false);
        await using (var database = new EntityDataContext())
        {
            // The parameter can't be used for the name of the database, which is created above.
            await database.Database.ExecuteSqlRawAsync("ALTER DATABASE \"" + this._databaseName + "\" SET timezone TO 'America/Sao_Paulo'").ConfigureAwait(false);
        }

        NpgsqlConnection.ClearAllPools();
        await new VersionSeasonSix.DataInitialization(this._contextProvider, new NullLoggerFactory())
            .CreateInitialDataAsync(1, false).ConfigureAwait(false);

        using var context = this._contextProvider.CreateNewConfigurationContext();
        this._gameConfiguration = (await context.GetAsync<GameConfiguration>().ConfigureAwait(false)).Single();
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
    /// The end of the VIP status is loaded in UTC, and extending it is saved.
    /// </summary>
    [Test]
    public async Task ExtendedVipStatusIsSavedAsync()
    {
        const string loginName = LoginName + "1";
        var validUntil = new DateTime(2027, 1, 5, 12, 30, 0, DateTimeKind.Utc);
        await this.CreateAccountAsync(loginName, validUntil).ConfigureAwait(false);

        using (var context = this._contextProvider.CreateNewPlayerContext(this._gameConfiguration))
        {
            var account = (await context.GetAccountByLoginNameAsync(loginName).ConfigureAwait(false))!;
            var grant = account.AttributeGrants.Single();
            Assert.That(grant.ValidUntil!.Value.Kind, Is.EqualTo(DateTimeKind.Utc));
            Assert.That(grant.ValidUntil, Is.EqualTo(validUntil));

            grant.ValidUntil = grant.ValidUntil.Value.AddDays(30);
            await context.SaveChangesAsync().ConfigureAwait(false);
        }

        Assert.That(await this.LoadValidUntilAsync(loginName).ConfigureAwait(false), Is.EqualTo(validUntil.AddDays(30)));
    }

    /// <summary>
    /// A local time doesn't prevent that the session is saved: it's converted to UTC.
    /// </summary>
    [Test]
    public async Task LocalTimeIsConvertedWhenSavingAsync()
    {
        const string loginName = LoginName + "2";
        var validUntil = new DateTime(2027, 1, 5, 12, 30, 0, DateTimeKind.Utc);
        await this.CreateAccountAsync(loginName, validUntil).ConfigureAwait(false);

        using (var context = this._contextProvider.CreateNewPlayerContext(this._gameConfiguration))
        {
            var account = (await context.GetAccountByLoginNameAsync(loginName).ConfigureAwait(false))!;
            account.AttributeGrants.Single().ValidUntil = validUntil.AddDays(1).ToLocalTime();
            await context.SaveChangesAsync().ConfigureAwait(false);
        }

        Assert.That(await this.LoadValidUntilAsync(loginName).ConfigureAwait(false), Is.EqualTo(validUntil.AddDays(1)));
    }

    private async Task<DateTime?> LoadValidUntilAsync(string loginName)
    {
        using var context = this._contextProvider.CreateNewPlayerContext(this._gameConfiguration);
        return (await context.GetAccountByLoginNameAsync(loginName).ConfigureAwait(false))!.AttributeGrants.Single().ValidUntil;
    }

    private async Task CreateAccountAsync(string loginName, DateTime validUntil)
    {
        using var context = this._contextProvider.CreateNewPlayerContext(this._gameConfiguration);
        var account = context.CreateNew<Account>();
        account.LoginName = loginName;
        account.PasswordHash = "hash";
        var grant = context.CreateNew<AccountAttributeGrant>();
        grant.Attribute = this._gameConfiguration.Attributes.First(a => a.Id == Stats.IsVip.Id);
        grant.Value = 1;
        grant.ValidUntil = validUntil;
        account.AttributeGrants.Add(grant);
        await context.SaveChangesAsync().ConfigureAwait(false);
    }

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
