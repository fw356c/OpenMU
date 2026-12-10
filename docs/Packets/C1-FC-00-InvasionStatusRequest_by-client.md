# C1 FC 00 - InvasionStatusRequest (by client)

## Is sent when

The client asks which invasions run and which of their monsters are alive (custom extension), while its window is open and now and then for its button.

## Causes the following actions on the server side

The server sends the monsters of the running invasions (InvasionStatus).

## Structure

| Index | Length | Data Type | Value | Description |
|-------|--------|-----------|-------|-------------|
| 0 | 1 |   Byte   | 0xC1  | [Packet type](PacketTypes.md) |
| 1 | 1 |    Byte   |   4   | Packet header - length of the packet |
| 2 | 1 |    Byte   | 0xFC  | Packet header - packet type identifier |
| 3 | 1 |    Byte   | 0x00  | Packet header - sub packet type identifier |