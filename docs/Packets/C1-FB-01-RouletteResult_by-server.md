# C1 FB 01 - RouletteResult (by server)

## Is sent when

The player spun the roulette (custom extension).

## Causes the following actions on the client side

The client runs the roulette to the prize, or shows why it couldn't be spun.

## Structure

| Index | Length | Data Type | Value | Description |
|-------|--------|-----------|-------|-------------|
| 0 | 1 |   Byte   | 0xC1  | [Packet type](PacketTypes.md) |
| 1 | 1 |    Byte   |   10   | Packet header - length of the packet |
| 2 | 1 |    Byte   | 0xFB  | Packet header - packet type identifier |
| 3 | 1 |    Byte   | 0x01  | Packet header - sub packet type identifier |
| 4 | 1 | Byte |  | Result; 0 won, 1 not enough of the currency, 2 the inventory is full, 3 the roulette is disabled. |
| 5 | 1 | Byte |  | PrizeIndex; The index of the won prize in the RouletteInformation. |
| 6 | 4 | IntegerLittleEndian |  | Balance; The amount of the currency the player has after the spin. |