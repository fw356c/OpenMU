# C1 FA 00 - JewelBankOpenRequest (by client)

## Is sent when

The player opens the window of the jewel bank (custom extension).

## Causes the following actions on the server side

The server sends the balances of the jewel bank of the account (JewelBankBalances).

## Structure

| Index | Length | Data Type | Value | Description |
|-------|--------|-----------|-------|-------------|
| 0 | 1 |   Byte   | 0xC1  | [Packet type](PacketTypes.md) |
| 1 | 1 |    Byte   |   4   | Packet header - length of the packet |
| 2 | 1 |    Byte   | 0xFA  | Packet header - packet type identifier |
| 3 | 1 |    Byte   | 0x00  | Packet header - sub packet type identifier |