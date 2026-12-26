# C2 F4 10 - CastleChestContents (by server)

## Is sent when

The castle chest was opened or its content changed (custom extension).

## Causes the following actions on the client side

The client shows the items and coins of the castle chest.

## Structure

| Index | Length | Data Type | Value | Description |
|-------|--------|-----------|-------|-------------|
| 0 | 1 |   Byte   | 0xC2  | [Packet type](PacketTypes.md) |
| 1 | 2 |    Short   |      | Packet header - length of the packet |
| 3 | 1 |    Byte   | 0xF4  | Packet header - packet type identifier |
| 4 | 1 |    Byte   | 0x10  | Packet header - sub packet type identifier |
| 5 | 1 | Boolean |  | IsOwnerGuildMaster; If true, the player may take items and coins. |
| 6 | 4 | IntegerLittleEndian |  | WCoinC |
| 10 | 4 | IntegerLittleEndian |  | WCoinP |
| 14 | 4 | IntegerLittleEndian |  | GoblinPoints |
| 18 | 2 | ShortLittleEndian |  | ItemCount |
| 20 | CastleChestItem.Length * ItemCount | Array of CastleChestItem |  | Items |

### CastleChestItem Structure

An item of the castle chest. Its size depends on the length of the item data.

| Index | Length | Data Type | Value | Description |
|-------|--------|-----------|-------|-------------|
| 0 | 2 | ShortLittleEndian |  | Slot |
| 2 | 1 | Byte |  | ItemLength |
| 3 |  | Binary |  | ItemData |