// <copyright file="PartyCodes.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlayerActions.Party;

using System.Collections.Concurrent;

/// <summary>
/// The codes of the chat commands /setparty and /joinparty: a player sets a code, and others join its party with it,
/// without a party request. The codes are kept while the game server is running.
/// </summary>
public static class PartyCodes
{
    private static readonly ConcurrentDictionary<string, Player> Owners = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Sets the code of the player. A former code of the player is removed.
    /// </summary>
    /// <param name="player">The player.</param>
    /// <param name="code">The code.</param>
    /// <returns><c>false</c>, if another player in the game uses the code already.</returns>
    public static bool TrySetCode(Player player, string code)
    {
        RemoveCodesOf(player);
        var owner = Owners.AddOrUpdate(code, player, (_, existing) => IsInGame(existing) ? existing : player);
        return owner == player;
    }

    /// <summary>
    /// Removes the codes of the player.
    /// </summary>
    /// <param name="player">The player.</param>
    public static void RemoveCodesOf(Player player)
    {
        foreach (var entry in Owners.Where(e => e.Value == player))
        {
            Owners.TryRemove(entry);
        }
    }

    /// <summary>
    /// Gets the player which set the code and is still in the game.
    /// </summary>
    /// <param name="code">The code.</param>
    /// <returns>The player; <c>null</c>, if nobody in the game set the code.</returns>
    public static Player? GetOwner(string code)
    {
        if (!Owners.TryGetValue(code, out var owner))
        {
            return null;
        }

        if (IsInGame(owner))
        {
            return owner;
        }

        Owners.TryRemove(new KeyValuePair<string, Player>(code, owner));
        return null;
    }

    private static bool IsInGame(Player player) =>
        player.SelectedCharacter is not null && player.PlayerState.CurrentState == PlayerState.EnteredWorld;
}
