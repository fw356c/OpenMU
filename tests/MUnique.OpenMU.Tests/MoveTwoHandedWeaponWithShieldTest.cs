// <copyright file="MoveTwoHandedWeaponWithShieldTest.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Tests;

using Moq;
using MUnique.OpenMU.DataModel;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.DataModel.Configuration.Items;
using MUnique.OpenMU.DataModel.Entities;
using MUnique.OpenMU.GameLogic;
using MUnique.OpenMU.GameLogic.PlayerActions.Items;
using MUnique.OpenMU.GameLogic.Views.Inventory;
using MUnique.OpenMU.GameServer.MessageHandler.Items;
using MUnique.OpenMU.Network.Packets;
using MUnique.OpenMU.Network.Packets.ClientToServer;

/// <summary>
/// Tests the equip of a two-handed weapon while a shield is worn, and that every item move request gets an
/// answer (the client sends no other item move until it has one).
/// </summary>
[TestFixture]
public class MoveTwoHandedWeaponWithShieldTest
{
    private const byte SwordGroup = 0;
    private const byte ShieldGroup = 6;
    private const byte FreeInventorySlot = 20;
    private const byte OtherFreeInventorySlot = 40;

    /// <summary>
    /// A two-handed weapon is not equipped while a shield is worn: the move fails with the item, so the client
    /// puts it back, and both items stay where they are.
    /// </summary>
    [Test]
    public async ValueTask TwoHandedWeaponIsRefusedWhileShieldIsWornAsync()
    {
        var player = await PlayerTestHelper.CreatePlayerAsync().ConfigureAwait(false);
        var shield = await AddAsync(player, CreateDefinition(player, ShieldGroup, 1, InventoryConstants.RightHandSlot), InventoryConstants.RightHandSlot).ConfigureAwait(false);
        var twoHanded = await AddAsync(player, CreateDefinition(player, SwordGroup, 2, InventoryConstants.LeftHandSlot), FreeInventorySlot).ConfigureAwait(false);
        var moveFailed = Mock.Get(player.ViewPlugIns.GetPlugIn<IItemMoveFailedPlugIn>()!);

        await new MoveItemAction().MoveItemAsync(player, FreeInventorySlot, Storages.Inventory, InventoryConstants.LeftHandSlot, Storages.Inventory).ConfigureAwait(false);

        moveFailed.Verify(p => p.ItemMoveFailedAsync(twoHanded), Times.Once);
        Assert.That(player.Inventory!.GetItem(FreeInventorySlot), Is.SameAs(twoHanded));
        Assert.That(player.Inventory.GetItem(InventoryConstants.RightHandSlot), Is.SameAs(shield));
        Assert.That(player.Inventory.GetItem(InventoryConstants.LeftHandSlot), Is.Null);
        Assert.That(player.Inventory.Items.Count(), Is.EqualTo(2));
    }

    /// <summary>
    /// After the refused equip the shield is taken off into the inventory as usual, and then the two-handed
    /// weapon goes on.
    /// </summary>
    [Test]
    public async ValueTask ShieldIsUnequippedAfterRefusalAndTwoHandedWeaponGoesOnAsync()
    {
        var player = await PlayerTestHelper.CreatePlayerAsync().ConfigureAwait(false);
        var shield = await AddAsync(player, CreateDefinition(player, ShieldGroup, 1, InventoryConstants.RightHandSlot), InventoryConstants.RightHandSlot).ConfigureAwait(false);
        var twoHanded = await AddAsync(player, CreateDefinition(player, SwordGroup, 2, InventoryConstants.LeftHandSlot), FreeInventorySlot).ConfigureAwait(false);
        var action = new MoveItemAction();

        await action.MoveItemAsync(player, FreeInventorySlot, Storages.Inventory, InventoryConstants.LeftHandSlot, Storages.Inventory).ConfigureAwait(false);
        await action.MoveItemAsync(player, InventoryConstants.RightHandSlot, Storages.Inventory, OtherFreeInventorySlot, Storages.Inventory).ConfigureAwait(false);
        await action.MoveItemAsync(player, FreeInventorySlot, Storages.Inventory, InventoryConstants.LeftHandSlot, Storages.Inventory).ConfigureAwait(false);

        Assert.That(player.Inventory!.GetItem(OtherFreeInventorySlot), Is.SameAs(shield));
        Assert.That(player.Inventory.GetItem(InventoryConstants.LeftHandSlot), Is.SameAs(twoHanded));
        Assert.That(player.Inventory.GetItem(InventoryConstants.RightHandSlot), Is.Null);
        Assert.That(player.Inventory.Items.Count(), Is.EqualTo(2));
    }

    /// <summary>
    /// A request which names a storage the server doesn't know (the client sent 255 for an item it held
    /// without a known source) is answered with a failed move, and nothing is moved. Before, it threw, and the
    /// client, which got no answer, refused every further item move until it was restarted.
    /// </summary>
    [Test]
    public async ValueTask RequestWithUnknownStorageIsAnsweredWithFailedMoveAsync()
    {
        var player = await PlayerTestHelper.CreatePlayerAsync().ConfigureAwait(false);
        var shield = await AddAsync(player, CreateDefinition(player, ShieldGroup, 1, InventoryConstants.RightHandSlot), InventoryConstants.RightHandSlot).ConfigureAwait(false);
        var moveFailed = Mock.Get(player.ViewPlugIns.GetPlugIn<IItemMoveFailedPlugIn>()!);
        var packet = new byte[ItemMoveRequestExtended.Length];
        _ = new ItemMoveRequestExtended(packet)
        {
            FromStorage = (ItemStorageKind)byte.MaxValue,
            FromSlot = byte.MaxValue,
            ToStorage = ItemStorageKind.Inventory,
            ToSlot = FreeInventorySlot,
        };

        await new ItemMoveExtendedHandlerPlugIn().HandlePacketAsync(player, packet).ConfigureAwait(false);

        moveFailed.Verify(p => p.ItemMoveFailedAsync(null), Times.Once);
        Assert.That(player.Inventory!.GetItem(InventoryConstants.RightHandSlot), Is.SameAs(shield));
        Assert.That(player.Inventory.GetItem(FreeInventorySlot), Is.Null);
    }

    private static ItemDefinition CreateDefinition(Player player, byte group, short number, int slot)
    {
        var definitionMock = new Mock<ItemDefinition>();
        definitionMock.SetupAllProperties();
        definitionMock.Setup(d => d.QualifiedCharacters).Returns(new List<CharacterClass>());
        definitionMock.Setup(d => d.PossibleItemOptions).Returns(new List<ItemOptionDefinition>());
        definitionMock.Setup(d => d.PossibleItemSetGroups).Returns(new List<ItemSetGroup>());
        definitionMock.Setup(d => d.BasePowerUpAttributes).Returns(new List<ItemBasePowerUpDefinition>());
        definitionMock.Setup(d => d.Requirements).Returns(new List<AttributeRequirement>());

        var slotTypeMock = new Mock<ItemSlotType>();
        slotTypeMock.Setup(s => s.ItemSlots).Returns(new List<int> { slot });
        definitionMock.Setup(d => d.ItemSlot).Returns(slotTypeMock.Object);

        var definition = definitionMock.Object;
        definition.Group = group;
        definition.Number = number;
        definition.Width = 2;
        definition.Height = group == ShieldGroup ? (byte)2 : (byte)4;
        definition.Durability = 100;
        definition.QualifiedCharacters.Add(player.SelectedCharacter!.CharacterClass!);
        player.GameContext.Configuration.Items.Add(definition);
        return definition;
    }

    private static async ValueTask<Item> AddAsync(Player player, ItemDefinition definition, byte slot)
    {
        var itemMock = new Mock<Item>();
        itemMock.SetupAllProperties();
        itemMock.Setup(i => i.ItemOptions).Returns(new List<ItemOptionLink>());
        itemMock.Setup(i => i.ItemSetGroups).Returns(new List<ItemOfItemSet>());
        var item = itemMock.Object;
        item.Definition = definition;
        item.Durability = definition.Durability;
        await player.Inventory!.AddItemAsync(slot, item).ConfigureAwait(false);
        return item;
    }
}
