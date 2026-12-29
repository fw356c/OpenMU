// <copyright file="BackupItemStorage.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic;

/// <summary>
/// A storage which keeps items backed up - to be able to revert them after cancellation of an action.
/// </summary>
public class BackupItemStorage
{
    private readonly IList<(Item Item, byte Slot)> _initialItemStates;

    /// <summary>
    /// Initializes a new instance of the <see cref="BackupItemStorage"/> class.
    /// </summary>
    /// <param name="itemStorage">The item storage.</param>
    public BackupItemStorage(ItemStorage itemStorage)
    {
        var items = new List<Item>();
        items.AddRange(itemStorage.Items);
        this.Items = items;
        this.Money = itemStorage.Money;
        this._initialItemStates = this.Items.Select(item => (item, item.ItemSlot)).ToList();
    }

    /// <summary>
    /// Gets the items which were in the storage when the backup was created.
    /// </summary>
    public ICollection<Item> Items { get; }

    /// <summary>
    /// Gets or sets the money.
    /// </summary>
    public int Money { get; set; }

    /// <summary>
    /// Returns the items of the temporary storage to the inventory, and puts all items back to the slot which they
    /// had when the backup was created.
    /// </summary>
    /// <param name="inventory">The inventory of which the backup was created.</param>
    /// <param name="temporaryStorage">The temporary storage. It's empty afterwards, except for items which found no place.</param>
    /// <param name="logger">The logger.</param>
    /// <param name="ownerName">The name of the owner of the inventory.</param>
    /// <returns><c>true</c>, if the inventory is the same as when the backup was created; <c>false</c>, if items
    /// were added or removed since then, so that the client has to be updated.</returns>
    /// <remarks>
    /// The backup only provides the slots. Which items the player has is determined by the inventory and the temporary
    /// storage: an item which left both of them since the backup was created (e.g. because it was sold, consumed or
    /// stacked onto another one) must not come back, and an item which was added must not disappear.
    /// </remarks>
    public async ValueTask<bool> RestoreAsync(IStorage inventory, IStorage? temporaryStorage, ILogger logger, string ownerName)
    {
        var ownedItems = new HashSet<Item>(ReferenceEqualityComparer.Instance);
        ownedItems.UnionWith(inventory.Items ?? []);
        ownedItems.UnionWith(temporaryStorage?.Items ?? []);

        var restoredItems = this._initialItemStates.Where(state => ownedItems.Contains(state.Item)).ToList();
        var addedItems = ownedItems.Except<Item>(restoredItems.Select(state => state.Item), ReferenceEqualityComparer.Instance).ToList();

        inventory.Clear();
        temporaryStorage?.Clear();

        var itemsWithoutPlace = new List<Item>();
        foreach (var (item, slot) in restoredItems.Concat(addedItems.Select(item => (Item: item, Slot: item.ItemSlot))))
        {
            try
            {
                item.ItemSlot = slot;
                if (!await inventory.AddItemAsync(slot, item).ConfigureAwait(false)
                    && !await inventory.AddItemAsync(item).ConfigureAwait(false))
                {
                    itemsWithoutPlace.Add(item);
                }
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error restoring item {item} to the inventory of {owner}.", item, ownerName);
            }
        }

        foreach (var item in itemsWithoutPlace)
        {
            logger.LogError("Found no place for item {item} in the inventory of {owner}.", item, ownerName);
            if (temporaryStorage is null || !await temporaryStorage.AddItemAsync(item).ConfigureAwait(false))
            {
                logger.LogError("Failed to restore item {item} of {owner}.", item, ownerName);
            }
        }

        return addedItems.Count == 0 && restoredItems.Count == this._initialItemStates.Count;
    }
}