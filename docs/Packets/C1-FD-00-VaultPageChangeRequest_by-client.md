# C1 FD 00 - VaultPageChangeRequest (by client)

## Is sent when

The player switches the page of the opened vault (custom extension).

## Causes the following actions on the server side

The server opens the page and sends its items (vault content) and the page information (VaultPageInformation).

## Structure

| Index | Length | Data Type | Value | Description |
|-------|--------|-----------|-------|-------------|
| 0 | 1 |   Byte   | 0xC1  | [Packet type](PacketTypes.md) |
| 1 | 1 |    Byte   |   5   | Packet header - length of the packet |
| 2 | 1 |    Byte   | 0xFD  | Packet header - packet type identifier |
| 3 | 1 |    Byte   | 0x00  | Packet header - sub packet type identifier |
| 4 | 1 | Byte |  | Page; The number of the page, starting at 1. |
