# C1 F4 12 - CastleChestTakeCoinsRequest (by client)

## Is sent when

The guild master of the castle owner takes coins out of the coin vault of the castle (custom extension).

## Causes the following actions on the server side

The server credits the coins to the account and answers with CastleChestResult and the new CastleChestContents.

## Structure

| Index | Length | Data Type | Value | Description |
|-------|--------|-----------|-------|-------------|
| 0 | 1 |   Byte   | 0xC1  | [Packet type](PacketTypes.md) |
| 1 | 1 |    Byte   |   9   | Packet header - length of the packet |
| 2 | 1 |    Byte   | 0xF4  | Packet header - packet type identifier |
| 3 | 1 |    Byte   | 0x12  | Packet header - sub packet type identifier |
| 4 | 1 | Byte |  | CoinType; 1 WCoin (C), 2 WCoin (P), 3 goblin points. |
| 5 | 4 | IntegerLittleEndian |  | Amount |