// <copyright file="ConfigurationReloader.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.EntityFramework;

using System.Threading;
using Microsoft.EntityFrameworkCore;
using MUnique.OpenMU.DataModel;
using MUnique.OpenMU.Interfaces;
using MUnique.OpenMU.Persistence.EntityFramework.Model;

/// <summary>
/// Reads parts of the configuration again from the database into the cached configuration,
/// which the running game servers use.
/// </summary>
internal sealed class ConfigurationReloader
{
    private readonly Func<IPersistenceContextProvider> _contextProvider;

    private readonly IConfigurationChangePublisher _changePublisher;

    /// <summary>
    /// Two reloads at the same time would both add the same new spawn areas.
    /// </summary>
    private readonly SemaphoreSlim _monsterSpawnLock = new(1, 1);

    /// <summary>
    /// Initializes a new instance of the <see cref="ConfigurationReloader"/> class.
    /// </summary>
    /// <param name="contextProvider">The context provider of the cached configuration.</param>
    /// <param name="changePublisher">The publisher, which tells the game servers about the changes.</param>
    public ConfigurationReloader(Func<IPersistenceContextProvider> contextProvider, IConfigurationChangePublisher changePublisher)
    {
        this._contextProvider = contextProvider;
        this._changePublisher = changePublisher;
    }

    /// <summary>
    /// Reads the configuration of the scope again from the database.
    /// </summary>
    /// <param name="scope">The scope.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The number of reloaded configuration objects.</returns>
    public ValueTask<int> ReloadAsync(ConfigurationReloadScope scope, CancellationToken cancellationToken) => scope switch
    {
        ConfigurationReloadScope.MerchantStores => this.ReloadMerchantStoresAsync(null, cancellationToken),
        ConfigurationReloadScope.Drops => this.ReloadDropsAsync(cancellationToken),
        ConfigurationReloadScope.MonsterSpawns => this.ReloadMonsterSpawnsAsync(cancellationToken),
        ConfigurationReloadScope.PlugIns => this.ReloadPlugInsAsync(cancellationToken),
        _ => throw new ArgumentOutOfRangeException(nameof(scope), scope, null),
    };

    /// <summary>
    /// Reads the items of merchant stores again from the database.
    /// </summary>
    /// <param name="itemStorageIds">The ids of item storages of which merchant stores are reloaded; <c>null</c> for all.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The number of reloaded merchant stores.</returns>
    public async ValueTask<int> ReloadMerchantStoresAsync(IReadOnlyCollection<Guid>? itemStorageIds, CancellationToken cancellationToken)
    {
        if (await this.GetCachedGameConfigurationAsync(cancellationToken).ConfigureAwait(false) is not { } gameConfiguration)
        {
            return 0;
        }

        var stores = gameConfiguration.Monsters
            .Select(monster => monster.MerchantStore)
            .OfType<DataModel.Entities.ItemStorage>()
            .Where(store => itemStorageIds is null || itemStorageIds.Contains(store.GetId()))
            .DistinctBy(store => store.GetId())
            .ToList();
        if (stores.Count == 0)
        {
            // e.g. the save of an inventory
            return 0;
        }

        var storeIds = stores.Select(store => store.GetId()).ToList();
        await using var context = new EntityDataContext();
        var items = await context.Set<Item>()
            .AsNoTracking()
            .Where(item => item.ItemStorageId != null && storeIds.Contains(item.ItemStorageId.Value))
            .Include(item => item.RawDefinition)
            .Include(item => item.RawStorePriceItemDefinition)
            .Include(item => item.RawItemOptions).ThenInclude(link => link.RawItemOption)
            .Include(item => item.JoinedItemSetGroups).ThenInclude(join => join.ItemOfItemSet)
            .AsSplitQuery()
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
        var itemsByStore = items.ToLookup(item => item.ItemStorageId!.Value);

        foreach (var store in stores)
        {
            ReplaceItems(store.Items, itemsByStore[store.GetId()], gameConfiguration);

            // Players who look at the store get its new items.
            await this._changePublisher.ConfigurationChangedAsync(store.GetType(), store.GetId(), store).ConfigureAwait(false);
        }

        return stores.Count;
    }

    /// <summary>
    /// Saves a copy of the spawn area, and spawns its monsters on the running servers.
    /// </summary>
    /// <param name="spawnArea">The spawn area.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns><see langword="true"/>, if it was saved.</returns>
    public async ValueTask<bool> AddSpawnAreaAsync(DataModel.Configuration.MonsterSpawnArea spawnArea, CancellationToken cancellationToken)
    {
        if (spawnArea.GameMap is not { } map || spawnArea.MonsterDefinition is not { } monster)
        {
            return false;
        }

        await using (var context = new EntityDataContext())
        {
            // Just the ids of the map and monster, so that the context doesn't track these objects of the running servers.
            context.Add(new MonsterSpawnArea
            {
                GameMapId = map.GetId(),
                MonsterDefinitionId = monster.GetId(),
                X1 = spawnArea.X1,
                Y1 = spawnArea.Y1,
                X2 = spawnArea.X2,
                Y2 = spawnArea.Y2,
                Direction = spawnArea.Direction,
                Quantity = spawnArea.Quantity,
                SpawnTrigger = spawnArea.SpawnTrigger,
                WaveNumber = spawnArea.WaveNumber,
                MaximumHealthOverride = spawnArea.MaximumHealthOverride,
                IsConfinedToArea = spawnArea.IsConfinedToArea,
            });
            await context.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        }

        await this.ReloadMonsterSpawnsAsync(cancellationToken).ConfigureAwait(false);
        return true;
    }

    /// <summary>
    /// Deletes the spawn area, and removes its monsters from the maps of the running servers.
    /// </summary>
    /// <param name="spawnArea">The spawn area.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns><see langword="true"/>, if it was deleted.</returns>
    public async ValueTask<bool> RemoveSpawnAreaAsync(DataModel.Configuration.MonsterSpawnArea spawnArea, CancellationToken cancellationToken)
    {
        var id = spawnArea.GetId();
        int count;
        await using (var context = new EntityDataContext())
        {
            count = await context.Set<MonsterSpawnArea>().Where(area => area.Id == id).ExecuteDeleteAsync(cancellationToken).ConfigureAwait(false);
        }

        await this.ReloadMonsterSpawnsAsync(cancellationToken).ConfigureAwait(false);
        return count > 0;
    }

    /// <summary>
    /// Replaces the items of the cached store by the ones of the database, item by item, so that the store isn't
    /// empty in between for a player who buys at the same time.
    /// </summary>
    private static void ReplaceItems(ICollection<DataModel.Entities.Item> cachedItems, IEnumerable<Item> loadedItems, DataModel.Configuration.GameConfiguration gameConfiguration)
    {
        var loadedItemIds = new HashSet<Guid>();
        foreach (var loadedItem in loadedItems)
        {
            loadedItemIds.Add(loadedItem.Id);
            var newItem = loadedItem.Clone(gameConfiguration);
            if (cachedItems.FirstOrDefault(item => item.GetId() == loadedItem.Id) is { } oldItem)
            {
                cachedItems.Remove(oldItem);
            }

            cachedItems.Add(newItem);
        }

        foreach (var removedItem in cachedItems.Where(item => !loadedItemIds.Contains(item.GetId())).ToList())
        {
            cachedItems.Remove(removedItem);
        }
    }

    private async ValueTask<int> ReloadDropsAsync(CancellationToken cancellationToken)
    {
        if (await this.GetCachedGameConfigurationAsync(cancellationToken).ConfigureAwait(false) is not { } gameConfiguration)
        {
            return 0;
        }

        await using var context = new EntityDataContext();
        var groups = await context.Set<DropItemGroup>()
            .AsNoTracking()
            .Include(group => group.RawMonster)
            .Include(group => group.RawSocketCountTable)
            .Include(group => group.JoinedPossibleItems).ThenInclude(join => join.ItemDefinition)
            .AsSplitQuery()
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
        var itemGroups = await context.Set<ItemDropItemGroup>()
            .AsNoTracking()
            .Include(group => group.RawMonster)
            .Include(group => group.RawSocketCountTable)
            .Include(group => group.JoinedPossibleItems).ThenInclude(join => join.ItemDefinition)
            .AsSplitQuery()
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        // Groups which aren't used yet are added where they are used, by the admin panel; these are the changed values.
        var count = 0;
        foreach (var loadedGroup in groups.Cast<object>().Concat(itemGroups))
        {
            if (gameConfiguration.GetObjectOfConfig(loadedGroup) is IAssignable cachedGroup)
            {
                cachedGroup.AssignValuesOf(loadedGroup, gameConfiguration);
                count++;
            }
        }

        return count;
    }

    /// <summary>
    /// Determines whether both spawn areas spawn the same.
    /// </summary>
    private static bool IsSameSpawn(DataModel.Configuration.MonsterSpawnArea left, DataModel.Configuration.MonsterSpawnArea right)
        => Equals(left.MonsterDefinition, right.MonsterDefinition)
           && Equals(left.GameMap, right.GameMap)
           && left.X1 == right.X1
           && left.Y1 == right.Y1
           && left.X2 == right.X2
           && left.Y2 == right.Y2
           && left.Direction == right.Direction
           && left.Quantity == right.Quantity
           && left.SpawnTrigger == right.SpawnTrigger
           && left.WaveNumber == right.WaveNumber
           && left.MaximumHealthOverride == right.MaximumHealthOverride
           && left.IsConfinedToArea == right.IsConfinedToArea;

    /// <summary>
    /// Reads the spawn areas again from the database. The NPCs of the changed and removed ones leave the maps of all
    /// game servers, and the ones of the changed and new ones spawn; all others stay as they are.
    /// </summary>
    private async ValueTask<int> ReloadMonsterSpawnsAsync(CancellationToken cancellationToken)
    {
        await this._monsterSpawnLock.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            return await this.ReloadMonsterSpawnsCoreAsync(cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            this._monsterSpawnLock.Release();
        }
    }

    private async ValueTask<int> ReloadMonsterSpawnsCoreAsync(CancellationToken cancellationToken)
    {
        if (await this.GetCachedGameConfigurationAsync(cancellationToken).ConfigureAwait(false) is not { } gameConfiguration)
        {
            return 0;
        }

        // Without the maps and monsters, which would be loaded once per spawn area, with the terrain of the map.
        await using var context = new EntityDataContext();
        var loadedAreas = await context.Set<MonsterSpawnArea>()
            .AsNoTracking()
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        var maps = gameConfiguration.Maps.ToDictionary(map => map.GetId());
        var monsters = gameConfiguration.Monsters.ToDictionary(monster => monster.GetId());
        var cachedAreas = gameConfiguration.Maps
            .SelectMany(map => map.MonsterSpawns.Select(area => (Map: map, Area: area)))
            .ToDictionary(entry => entry.Area.GetId());

        var loadedIds = loadedAreas.Select(area => area.Id).ToHashSet();
        var removed = cachedAreas.Where(entry => !loadedIds.Contains(entry.Key)).Select(entry => entry.Value).ToList();
        foreach (var (map, area) in removed)
        {
            map.MonsterSpawns.Remove(area);
            await this._changePublisher.ConfigurationRemovedAsync(area.GetType(), area.GetId()).ConfigureAwait(false);
        }

        var spawning = new List<DataModel.Configuration.MonsterSpawnArea>();
        foreach (var loaded in loadedAreas)
        {
            if (loaded.GameMapId is not { } mapId
                || loaded.MonsterDefinitionId is not { } monsterId
                || !maps.TryGetValue(mapId, out var map)
                || !monsters.TryGetValue(monsterId, out var monster))
            {
                // A map or monster which was added to the database since the start; the running servers don't know it.
                continue;
            }

            loaded.GameMap = map;
            loaded.MonsterDefinition = monster;
            if (!cachedAreas.TryGetValue(loaded.Id, out var cached))
            {
                var newArea = loaded.Clone(gameConfiguration);
                map.MonsterSpawns.Add(newArea);
                spawning.Add(newArea);
                continue;
            }

            if (IsSameSpawn(cached.Area, loaded))
            {
                continue;
            }

            await this._changePublisher.ConfigurationRemovedAsync(cached.Area.GetType(), loaded.Id).ConfigureAwait(false);
            if (!ReferenceEquals(cached.Map, map))
            {
                cached.Map.MonsterSpawns.Remove(cached.Area);
                map.MonsterSpawns.Add(cached.Area);
            }

            ((IAssignable)cached.Area).AssignValuesOf(loaded, gameConfiguration);
            spawning.Add(cached.Area);
        }

        if (removed.Count + spawning.Count == 0)
        {
            return 0;
        }

        // So that later changes, e.g. of the admin panel, find the new spawn areas.
        (this._contextProvider().RepositoryProvider as CacheAwareRepositoryProvider)?.RefreshConfigurationCaches();
        foreach (var area in spawning)
        {
            await this._changePublisher.ConfigurationAddedAsync(area.GetType(), area.GetId(), area).ConfigureAwait(false);
        }

        return removed.Count + spawning.Count;
    }

    private async ValueTask<int> ReloadPlugInsAsync(CancellationToken cancellationToken)
    {
        if (await this.GetCachedGameConfigurationAsync(cancellationToken).ConfigureAwait(false) is not { } gameConfiguration)
        {
            return 0;
        }

        await using var context = new EntityDataContext();
        var configurations = await context.Set<PlugInConfiguration>()
            .AsNoTracking()
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        var count = 0;
        foreach (var loaded in configurations)
        {
            var cached = gameConfiguration.PlugInConfigurations.FirstOrDefault(configuration => configuration.GetId() == loaded.Id);
            if (cached is null
                || (cached.IsActive == loaded.IsActive && cached.CustomConfiguration == loaded.CustomConfiguration))
            {
                // Only the changed ones, so that plugins which hold a state aren't configured again for nothing.
                continue;
            }

            cached.IsActive = loaded.IsActive;
            cached.CustomConfiguration = loaded.CustomConfiguration;
            await this._changePublisher.ConfigurationChangedAsync(cached.GetType(), cached.GetId(), cached).ConfigureAwait(false);
            count++;
        }

        return count;
    }

    private async ValueTask<DataModel.Configuration.GameConfiguration?> GetCachedGameConfigurationAsync(CancellationToken cancellationToken)
    {
        using var configurationContext = this._contextProvider().CreateNewConfigurationContext();
        return (await configurationContext.GetAsync<DataModel.Configuration.GameConfiguration>(cancellationToken).ConfigureAwait(false)).FirstOrDefault();
    }
}
