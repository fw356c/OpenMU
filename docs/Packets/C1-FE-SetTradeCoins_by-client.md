# C1 FE - SetTradeCoins (by client)

## Is sent when

The player offers account coins in the opened trade (custom extension).

## Causes the following actions on the server side

The offer replaces the previous one of the player, if the coins are allowed by the server (see PlayerShopPriceTypesExtended) and available. Both traders get the new offer (TradeCoinsUpdate). The coins stay in the account until the trade is finished.

## Structure

| Index | Length | Data Type | Value | Description |
|-------|--------|-----------|-------|-------------|
| 0 | 1 |   Byte   | 0xC1  | [Packet type](PacketTypes.md) |
| 1 | 1 |    Byte   |   10   | Packet header - length of the packet |
| 2 | 1 |    Byte   | 0xFE  | Packet header - packet type identifier |
| 4 | 4 | IntegerLittleEndian |  | Amount; The amount of coins; 0, if no coins are offered. |
| 8 | 2 | ShortLittleEndian |  | CoinType; The coins, with the values of PriceItemType of PlayerShopItemExtended: 0xFFF0 = WCoin (C), 0xFFF1 = WCoin (P), 0xFFF2 = Goblin Points. |