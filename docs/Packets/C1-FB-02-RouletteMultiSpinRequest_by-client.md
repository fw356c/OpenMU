# C1 FB 02 - RouletteMultiSpinRequest (by client)

## Is sent when

The player spins the roulette several times at once, e.g. ten times (custom extension).

## Causes the following actions on the server side

The server takes the price of all spins, draws a prize for each, puts them into the inventory and sends the results (RouletteMultiSpinResult); without the currency or the inventory space for all spins, it spins none.

## Structure

| Index | Length | Data Type | Value | Description |
|-------|--------|-----------|-------|-------------|
| 0 | 1 |   Byte   | 0xC1  | [Packet type](PacketTypes.md) |
| 1 | 1 |    Byte   |   5   | Packet header - length of the packet |
| 2 | 1 |    Byte   | 0xFB  | Packet header - packet type identifier |
| 3 | 1 |    Byte   | 0x02  | Packet header - sub packet type identifier |
| 4 | 1 | Byte |  | Count; The number of spins. |