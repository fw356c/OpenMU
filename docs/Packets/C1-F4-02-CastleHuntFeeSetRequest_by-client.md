# C1 F4 02 - CastleHuntFeeSetRequest (by client)

## Is sent when

The guild master of the castle owner sets the entry fee of the Land of Trials in the window of its guard (custom extension).

## Causes the following actions on the server side

The server checks the fee against the limits of the configuration, saves it and answers with CastleHuntFeeSetResult.

## Structure

| Index | Length | Data Type | Value | Description |
|-------|--------|-----------|-------|-------------|
| 0 | 1 |   Byte   | 0xC1  | [Packet type](PacketTypes.md) |
| 1 | 1 |    Byte   |      | Packet header - length of the packet |
| 2 | 1 |    Byte   | 0xF4  | Packet header - packet type identifier |
| 3 | 1 |    Byte   | 0x02  | Packet header - sub packet type identifier |
| 4 | 4 | IntegerLittleEndian |  | Zen |
| 8 | 4 | IntegerLittleEndian |  | WCoinC |
| 12 | 4 | IntegerLittleEndian |  | WCoinP |
| 16 | 4 | IntegerLittleEndian |  | GoblinPoints |
| 20 | 1 | Boolean |  | OpenToOthers; If true, players outside of the guild and alliance of the castle owner can enter. |
| 21 | 1 | Byte |  | ItemCount; The number of fee items, up to 4. |
| 22 | CastleHuntFeeItem.Length * ItemCount | Array of CastleHuntFeeItem |  | Items |

### CastleHuntFeeItem Structure

An item which is asked for as part of the entry fee.

Length: 5 Bytes

| Index | Length | Data Type | Value | Description |
|-------|--------|-----------|-------|-------------|
| 0 | 1 | Byte |  | ItemGroup |
| 1 | 2 | ShortLittleEndian |  | ItemNumber |
| 3 | 1 | Byte |  | ItemLevel |
| 4 | 1 | Byte |  | Quantity |