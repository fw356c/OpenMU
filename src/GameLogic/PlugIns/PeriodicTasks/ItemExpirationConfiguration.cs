// <copyright file="ItemExpirationConfiguration.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlugIns;

/// <summary>
/// The configuration of the <see cref="ItemExpirationPlugIn"/>.
/// </summary>
public class ItemExpirationConfiguration
{
    /// <summary>
    /// Gets or sets the time between two checks for expired items. An item expires on time, but the player
    /// is told and the client is updated at the next check.
    /// </summary>
    public TimeSpan CheckInterval { get; set; } = TimeSpan.FromMinutes(1);

    /// <summary>
    /// Gets or sets the time after its expiration at which an expired item is removed from the inventory.
    /// Until then, the player can still sell it to an NPC merchant. If it's <c>null</c>, expired items stay
    /// in the inventory until the player gets rid of them.
    /// </summary>
    public TimeSpan? RemoveAfter { get; set; } = TimeSpan.FromDays(1);
}
