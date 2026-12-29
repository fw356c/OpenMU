# C1 FE - TradeCoinsUpdate (by server)

## Is sent when

One of the traders changed the offered account coins, or the change of the player was refused (custom extension).

## Causes the following actions on the client side

The client shows the coins in the trade window. It overrides the previous offer of the same trader.

## Structure

| Index | Length | Data Type | Value | Description |
|-------|--------|-----------|-------|-------------|
| 0 | 1 |   Byte   | 0xC1  | [Packet type](PacketTypes.md) |
| 1 | 1 |    Byte   |   10   | Packet header - length of the packet |
| 2 | 1 |    Byte   | 0xFE  | Packet header - packet type identifier |
| 3 | 1 | Boolean |  | IsOwnOffer; If true, it's the offer of the player who receives the message; otherwise, of the trade partner. |
| 4 | 4 | IntegerLittleEndian |  | Amount; The amount of coins; 0, if no coins are offered. |
| 8 | 2 | ShortLittleEndian |  | CoinType; The coins, with the values of PriceItemType of PlayerShopItemExtended: 0xFFF0 = WCoin (C), 0xFFF1 = WCoin (P), 0xFFF2 = Goblin Points. |