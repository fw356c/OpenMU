# C2 FB 00 - RouletteInformation (by server)

## Is sent when

The roulette was opened (custom extension).

## Causes the following actions on the client side

The client shows the window of the roulette with its prizes, the price of a spin and the balance of the player.

## Structure

| Index | Length | Data Type | Value | Description |
|-------|--------|-----------|-------|-------------|
| 0 | 1 |   Byte   | 0xC2  | [Packet type](PacketTypes.md) |
| 1 | 2 |    Short   |      | Packet header - length of the packet |
| 3 | 1 |    Byte   | 0xFB  | Packet header - packet type identifier |
| 4 | 1 |    Byte   | 0x00  | Packet header - sub packet type identifier |
| 5 | 1 | Byte |  | Currency; What a spin costs: 0 an item, 1 zen, 2 WCoin (C), 3 WCoin (P), 4 goblin points. |
| 6 | 1 | Byte |  | CoinGroup; The group of the item a spin costs, if the currency is an item. |
| 7 | 2 | ShortLittleEndian |  | CoinNumber; The number of the item a spin costs, if the currency is an item. |
| 9 | 1 | Byte |  | CoinLevel; The level of the item a spin costs, if the currency is an item. |
| 10 | 4 | IntegerLittleEndian |  | Price; The amount of the currency a spin costs. |
| 14 | 4 | IntegerLittleEndian |  | Balance; The amount of the currency the player has. |
| 18 | 1 | Byte |  | PrizeCount |
| 19 | RoulettePrize.Length * PrizeCount | Array of RoulettePrize |  | Prizes |

### RoulettePrize Structure

A prize of the roulette. Its chance isn't sent.

Length: 6 Bytes

| Index | Length | Data Type | Value | Description |
|-------|--------|-----------|-------|-------------|
| 0 | 1 | Byte |  | ItemGroup |
| 1 | 2 | ShortLittleEndian |  | ItemNumber |
| 3 | 1 | Byte |  | ItemLevel |
| 4 | 1 | Byte |  | Count; The number of items of the prize. |
| 5 | 1 | Byte |  | Rarity; The rarity, which gives the prize its colour: 0 common, 1 uncommon, 2 rare, 3 epic, 4 legendary. |