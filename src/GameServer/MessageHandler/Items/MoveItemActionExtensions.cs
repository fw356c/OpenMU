// <copyright file="MoveItemActionExtensions.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameServer.MessageHandler.Items;

using Microsoft.Extensions.Logging;
using MUnique.OpenMU.GameLogic;
using MUnique.OpenMU.GameLogic.PlayerActions.Items;
using MUnique.OpenMU.GameLogic.Views.Inventory;
using MUnique.OpenMU.GameServer.RemoteView.Inventory;
using MUnique.OpenMU.Network.Packets;

/// <summary>
/// Extensions for the <see cref="MoveItemAction"/>, to handle the item move requests of the client.
/// </summary>
internal static class MoveItemActionExtensions
{
    /// <summary>
    /// Moves the item between the storages named by a request of the client.
    /// </summary>
    /// <remarks>
    /// Every request gets an answer: the client sends no other item move until it has one. A storage kind which
    /// the server doesn't know is answered with a failed move, instead of an exception which answers nothing.
    /// </remarks>
    /// <param name="action">The move item action.</param>
    /// <param name="player">The player.</param>
    /// <param name="fromSlot">From slot.</param>
    /// <param name="fromStorage">From storage, as the client named it.</param>
    /// <param name="toSlot">To slot.</param>
    /// <param name="toStorage">To storage, as the client named it.</param>
    public static async ValueTask MoveRequestedItemAsync(this MoveItemAction action, Player player, byte fromSlot, ItemStorageKind fromStorage, byte toSlot, ItemStorageKind toStorage)
    {
        if (!fromStorage.TryConvert(out var from) || !toStorage.TryConvert(out var to))
        {
            player.Logger.LogWarning(
                "Player {0} requested to move an item from the storage {1} into the storage {2}, at least one of which is unknown.",
                player,
                fromStorage,
                toStorage);
            await player.InvokeViewPlugInAsync<IItemMoveFailedPlugIn>(p => p.ItemMoveFailedAsync(null)).ConfigureAwait(false);
            return;
        }

        await action.MoveItemAsync(player, fromSlot, from, toSlot, to).ConfigureAwait(false);
    }
}
