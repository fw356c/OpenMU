# C1 26 FE - MaximumHealthAndShieldSeason2 (by server)

## Is sent when

When the maximum health or shield of the character changed. This is the variant for season 2 clients (1.02c), which use 32-bit values, aligned to 4 bytes like the original server did.

## Causes the following actions on the client side

The maximum health and shield is updated on the game client user interface.

## Structure

| Index | Length | Data Type | Value | Description |
|-------|--------|-----------|-------|-------------|
| 0 | 1 |   Byte   | 0xC1  | [Packet type](PacketTypes.md) |
| 1 | 1 |    Byte   |   12   | Packet header - length of the packet |
| 2 | 1 |    Byte   | 0x26  | Packet header - packet type identifier |
| 3 | 1 |    Byte   | 0xFE  | Packet header - sub packet type identifier |
| 4 | 4 | IntegerLittleEndian |  | Health |
| 8 | 4 | IntegerLittleEndian |  | Shield |