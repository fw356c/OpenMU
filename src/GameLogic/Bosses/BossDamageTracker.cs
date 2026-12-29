// <copyright file="BossDamageTracker.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.Bosses;

/// <summary>
/// Sums up the damage which each character dealt to a boss, to find out who gets its drop.
/// </summary>
public sealed class BossDamageTracker
{
    private readonly object _lock = new();

    /// <summary>
    /// The damage by the id of the character, so that a player who logs in again keeps it.
    /// </summary>
    private readonly Dictionary<Guid, (Player Player, long Damage)> _damages = new();

    /// <summary>
    /// Adds the damage of a hit.
    /// </summary>
    /// <param name="player">The player who dealt it, also by a summon or a pet.</param>
    /// <param name="damage">The damage.</param>
    public void Add(Player player, long damage)
    {
        if (damage <= 0 || player.SelectedCharacter is not { } character)
        {
            return;
        }

        lock (this._lock)
        {
            this._damages.TryGetValue(character.Id, out var entry);
            this._damages[character.Id] = (player, entry.Damage + damage);
        }
    }

    /// <summary>
    /// Forgets all damage.
    /// </summary>
    public void Clear()
    {
        lock (this._lock)
        {
            this._damages.Clear();
        }
    }

    /// <summary>
    /// Gets the player who gets the drop: of the party which dealt the most damage together, the member who dealt the
    /// most. A player without a party counts alone, and only who is still on the map can get the drop.
    /// </summary>
    /// <param name="map">The map of the boss.</param>
    /// <returns>The player; <c>null</c>, if nobody who dealt damage is on the map anymore.</returns>
    public Player? GetDropOwner(GameMap map)
    {
        (Player Player, long Damage)[] damages;
        lock (this._lock)
        {
            damages = [.. this._damages.Values];
        }

        return damages
            .GroupBy(entry => (object?)entry.Player.Party ?? entry.Player)
            .OrderByDescending(group => group.Sum(entry => entry.Damage))
            .Select(group => group
                .Where(entry => entry.Player.CurrentMap == map && entry.Player.SelectedCharacter is not null)
                .OrderByDescending(entry => entry.Damage)
                .Select(entry => entry.Player)
                .FirstOrDefault())
            .FirstOrDefault(player => player is not null);
    }
}
