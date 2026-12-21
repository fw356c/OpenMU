# C1 FB 02 - RouletteMultiSpinResult (by server)

## Is sent when

The player spun the roulette several times at once (custom extension).

## Causes the following actions on the client side

The client runs the roulette and lists the won prizes, or shows why it couldn't be spun.

## Structure

| Index | Length | Data Type | Value | Description |
|-------|--------|-----------|-------|-------------|
| 0 | 1 |   Byte   | 0xC1  | [Packet type](PacketTypes.md) |
| 1 | 1 |    Byte   |      | Packet header - length of the packet |
| 2 | 1 |    Byte   | 0xFB  | Packet header - packet type identifier |
| 3 | 1 |    Byte   | 0x02  | Packet header - sub packet type identifier |
| 4 | 1 | Byte |  | Result; 0 won, 1 not enough of the currency, 2 the inventory is full, 3 the roulette is disabled. |
| 5 | 4 | IntegerLittleEndian |  | Balance; The amount of the currency the player has after the spins. |
| 9 | 1 | Byte |  | PrizeCount |
| 10 | RouletteWonPrize.Length * PrizeCount | Array of RouletteWonPrize |  | Prizes |

### RouletteWonPrize Structure

A prize won by one of the spins.

Length: 1 Bytes

| Index | Length | Data Type | Value | Description |
|-------|--------|-----------|-------|-------------|
| 0 | 1 | Byte |  | PrizeIndex; The index of the won prize in the RouletteInformation. |