# C1 F4 11 - CastleChestTakeItemRequest (by client)

## Is sent when

The guild master of the castle owner takes an item out of the castle chest (custom extension).

## Causes the following actions on the server side

The server moves the item into the inventory and answers with CastleChestResult and the new CastleChestContents.

## Structure

| Index | Length | Data Type | Value | Description |
|-------|--------|-----------|-------|-------------|
| 0 | 1 |   Byte   | 0xC1  | [Packet type](PacketTypes.md) |
| 1 | 1 |    Byte   |   6   | Packet header - length of the packet |
| 2 | 1 |    Byte   | 0xF4  | Packet header - packet type identifier |
| 3 | 1 |    Byte   | 0x11  | Packet header - sub packet type identifier |
| 4 | 2 | ShortLittleEndian |  | Slot |