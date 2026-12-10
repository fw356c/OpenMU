# C1 FB 01 - RouletteSpinRequest (by client)

## Is sent when

The player spins the roulette (custom extension).

## Causes the following actions on the server side

The server takes the price, draws a prize, puts it into the inventory and sends the result (RouletteResult).

## Structure

| Index | Length | Data Type | Value | Description |
|-------|--------|-----------|-------|-------------|
| 0 | 1 |   Byte   | 0xC1  | [Packet type](PacketTypes.md) |
| 1 | 1 |    Byte   |   4   | Packet header - length of the packet |
| 2 | 1 |    Byte   | 0xFB  | Packet header - packet type identifier |
| 3 | 1 |    Byte   | 0x01  | Packet header - sub packet type identifier |