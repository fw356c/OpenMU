# C1 27 FE - MaximumManaAndAbilitySeason2 (by server)

## Is sent when

When the maximum mana or ability of the character changed. This is the variant for season 2 clients (1.02c), which use 32-bit values, aligned to 4 bytes like the original server did.

## Causes the following actions on the client side

The maximum mana and ability is updated on the game client user interface.

## Structure

| Index | Length | Data Type | Value | Description |
|-------|--------|-----------|-------|-------------|
| 0 | 1 |   Byte   | 0xC1  | [Packet type](PacketTypes.md) |
| 1 | 1 |    Byte   |   12   | Packet header - length of the packet |
| 2 | 1 |    Byte   | 0x27  | Packet header - packet type identifier |
| 3 | 1 |    Byte   | 0xFE  | Packet header - sub packet type identifier |
| 4 | 4 | IntegerLittleEndian |  | Mana |
| 8 | 4 | IntegerLittleEndian |  | Ability |