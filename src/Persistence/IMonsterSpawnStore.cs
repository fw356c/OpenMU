// <copyright file="IMonsterSpawnStore.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence;

using System.Threading;
using MUnique.OpenMU.DataModel.Configuration;

/// <summary>
/// Saves monster spawn areas to, and deletes them from the database, and applies it to the maps of all running servers.
/// </summary>
public interface IMonsterSpawnStore
{
    /// <summary>
    /// Saves a copy of the spawn area, and spawns its monsters.
    /// </summary>
    /// <param name="spawnArea">The spawn area, with the map and monster of the configuration of the running servers.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns><see langword="true"/>, if it was saved.</returns>
    ValueTask<bool> AddSpawnAreaAsync(MonsterSpawnArea spawnArea, CancellationToken cancellationToken = default);

    /// <summary>
    /// Deletes the spawn area, and removes its monsters from the maps.
    /// </summary>
    /// <param name="spawnArea">The spawn area of the configuration of the running servers.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns><see langword="true"/>, if it was deleted.</returns>
    ValueTask<bool> RemoveSpawnAreaAsync(MonsterSpawnArea spawnArea, CancellationToken cancellationToken = default);
}
