// <copyright file="ConfigurationReloadScope.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence;

/// <summary>
/// The part of the configuration which is read again from the database by an <see cref="IConfigurationReloader"/>.
/// </summary>
public enum ConfigurationReloadScope
{
    /// <summary>
    /// The items of the merchant stores of the NPCs.
    /// </summary>
    MerchantStores,

    /// <summary>
    /// The drop item groups of monsters, maps and items, e.g. boxes.
    /// </summary>
    Drops,

    /// <summary>
    /// The plugin configurations, e.g. the schedules of the events.
    /// </summary>
    PlugIns,

    /// <summary>
    /// The spawn areas of the monsters and NPCs on the maps; only the changed ones spawn again.
    /// </summary>
    MonsterSpawns,
}
