# C1 FB 00 - RouletteOpenRequest (by client)

## Is sent when

The player opens the window of the roulette (custom extension).

## Causes the following actions on the server side

The server sends the prizes, the price of a spin and the balance of the player (RouletteInformation).

## Structure

| Index | Length | Data Type | Value | Description |
|-------|--------|-----------|-------|-------------|
| 0 | 1 |   Byte   | 0xC1  | [Packet type](PacketTypes.md) |
| 1 | 1 |    Byte   |   4   | Packet header - length of the packet |
| 2 | 1 |    Byte   | 0xFB  | Packet header - packet type identifier |
| 3 | 1 |    Byte   | 0x00  | Packet header - sub packet type identifier |