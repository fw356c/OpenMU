// <copyright file="EnumExtensions.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameServer.RemoteView.Inventory;

using MUnique.OpenMU.GameLogic;
using MUnique.OpenMU.GameLogic.Views.Inventory;
using MUnique.OpenMU.GameLogic.Views.PlayerShop;
using MUnique.OpenMU.Network.Packets;
using MUnique.OpenMU.Network.Packets.ServerToClient;

/// <summary>
/// Extension methods to convert enum values.
/// </summary>
public static class EnumExtensions
{
    /// <summary>
    /// Converts the enum value into the enum type used in the packets.
    /// </summary>
    /// <param name="storage">The enum value.</param>
    /// <returns>The converted value.</returns>
    public static ItemStorageKind Convert(this Storages storage)
    {
        return storage switch
        {
            Storages.Inventory => ItemStorageKind.Inventory,
            Storages.ChaosMachine => ItemStorageKind.ChaosMachine,
            Storages.PersonalStore => ItemStorageKind.PlayerShop,
            Storages.Trade => ItemStorageKind.Trade,
            Storages.Vault => ItemStorageKind.Vault,
            Storages.PetTrainer => ItemStorageKind.PetTrainer,
            Storages.Refinery => ItemStorageKind.Refinery,
            Storages.Smelting => ItemStorageKind.Smelting,
            Storages.ItemRestore => ItemStorageKind.ItemRestore,
            Storages.ChaosCardMaster => ItemStorageKind.ChaosCardMaster,
            Storages.CherryBlossomSpirit => ItemStorageKind.CherryBlossomSpirit,
            Storages.SeedCrafting => ItemStorageKind.SeedCrafting,
            Storages.SeedSphereCrafting => ItemStorageKind.SeedSphereCrafting,
            Storages.SeedMountCrafting => ItemStorageKind.SeedMountCrafting,
            Storages.SeedUnmountCrafting => ItemStorageKind.SeedUnmountCrafting,
            Storages.LuckyItemTrade => ItemStorageKind.LuckyItemTrade,
            Storages.LuckyItemRefinery => ItemStorageKind.LuckyItemRefinery,
            _ => throw new NotImplementedException($"Unhandled case {storage}."),
        };
    }

    /// <summary>
    /// Converts the enum value into the enum type used in the packets.
    /// </summary>
    /// <param name="storage">The enum value.</param>
    /// <returns>The converted value.</returns>
    public static Storages Convert(this ItemStorageKind storage)
    {
        return storage.TryConvert(out var converted)
            ? converted
            : throw new NotImplementedException($"Unhandled case {storage}.");
    }

    /// <summary>
    /// Converts the storage kind of a packet into the storage of the game logic, if there is one.
    /// </summary>
    /// <remarks>
    /// A request sent by a client is not trusted to name a known storage: the handlers answer an unknown one
    /// with a failed move, so the client doesn't wait for an answer forever.
    /// </remarks>
    /// <param name="storage">The storage kind of the packet.</param>
    /// <param name="converted">The storage of the game logic.</param>
    /// <returns><c>true</c>, if the storage kind is known; otherwise, <c>false</c>.</returns>
    public static bool TryConvert(this ItemStorageKind storage, out Storages converted)
    {
        Storages? result = storage switch
        {
            ItemStorageKind.Inventory => Storages.Inventory,
            ItemStorageKind.ChaosMachine => Storages.ChaosMachine,
            ItemStorageKind.PlayerShop => Storages.PersonalStore,
            ItemStorageKind.Trade => Storages.Trade,
            ItemStorageKind.Vault => Storages.Vault,
            ItemStorageKind.PetTrainer => Storages.PetTrainer,
            ItemStorageKind.Refinery => Storages.Refinery,
            ItemStorageKind.Smelting => Storages.Smelting,
            ItemStorageKind.ItemRestore => Storages.ItemRestore,
            ItemStorageKind.ChaosCardMaster => Storages.ChaosCardMaster,
            ItemStorageKind.CherryBlossomSpirit => Storages.CherryBlossomSpirit,
            ItemStorageKind.SeedCrafting => Storages.SeedCrafting,
            ItemStorageKind.SeedSphereCrafting => Storages.SeedSphereCrafting,
            ItemStorageKind.SeedMountCrafting => Storages.SeedMountCrafting,
            ItemStorageKind.SeedUnmountCrafting => Storages.SeedUnmountCrafting,
            ItemStorageKind.LuckyItemTrade => Storages.LuckyItemTrade,
            ItemStorageKind.LuckyItemRefinery => Storages.LuckyItemRefinery,
            _ => null,
        };
        converted = result ?? default;
        return result.HasValue;
    }

    /// <summary>
    /// Converts the enum value into the enum type used in the packets.
    /// </summary>
    /// <param name="reason">The enum value.</param>
    /// <returns>The converted value.</returns>
    public static ItemPickUpRequestFailed.ItemPickUpFailReason Convert(this ItemPickFailReason reason)
    {
        return reason switch
        {
            ItemPickFailReason.General => ItemPickUpRequestFailed.ItemPickUpFailReason.General,
            ItemPickFailReason.ItemStacked => ItemPickUpRequestFailed.ItemPickUpFailReason.ItemStacked,
            ItemPickFailReason.MaximumInventoryMoneyReached => ItemPickUpRequestFailed.ItemPickUpFailReason.__MaximumInventoryMoneyReached,
            _ => throw new NotImplementedException($"Unhandled case {reason}"),
        };
    }

    /// <summary>
    /// Converts the enum value into the enum type used in the packets.
    /// </summary>
    /// <param name="result">The enum value.</param>
    /// <returns>The converted value.</returns>
    public static PlayerShopSetItemPriceResponse.ItemPriceSetResult Convert(this ItemPriceResult result)
    {
        return result switch
        {
            ItemPriceResult.Failed => PlayerShopSetItemPriceResponse.ItemPriceSetResult.Failed,
            ItemPriceResult.Success => PlayerShopSetItemPriceResponse.ItemPriceSetResult.Success,
            ItemPriceResult.ItemSlotOutOfRange => PlayerShopSetItemPriceResponse.ItemPriceSetResult.ItemSlotOutOfRange,
            ItemPriceResult.ItemNotFound => PlayerShopSetItemPriceResponse.ItemPriceSetResult.ItemNotFound,
            ItemPriceResult.PriceNegative => PlayerShopSetItemPriceResponse.ItemPriceSetResult.PriceNegative,
            ItemPriceResult.ItemIsBlocked => PlayerShopSetItemPriceResponse.ItemPriceSetResult.ItemIsBlocked,
            ItemPriceResult.CharacterLevelTooLow => PlayerShopSetItemPriceResponse.ItemPriceSetResult.CharacterLevelTooLow,
            _ => throw new NotImplementedException($"Unhandled case {result}."),
        };
    }
}