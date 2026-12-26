# C1 F4 20 - CraftingBonusInformation (by server)

## Is sent when

The player opened a crafting dialog, e.g. the chaos machine, or the crafting bonus of the castle owner or of the crywolf fortress changed for the player (custom extension).

## Causes the following actions on the client side

The crafting dialog shows the bonuses separately next to the success rate which the client calculated, and the resulting success rate.

## Structure

| Index | Length | Data Type | Value | Description |
|-------|--------|-----------|-------|-------------|
| 0 | 1 |   Byte   | 0xC1  | [Packet type](PacketTypes.md) |
| 1 | 1 |    Byte   |   10   | Packet header - length of the packet |
| 2 | 1 |    Byte   | 0xF4  | Packet header - packet type identifier |
| 3 | 1 |    Byte   | 0x20  | Packet header - sub packet type identifier |
| 4 | 2 | ShortLittleEndian |  | CastleBonus; The bonus in percentage points of the alliance which owns the castle. A signed 16-bit integer (two's complement). |
| 6 | 2 | ShortLittleEndian |  | CrywolfBonus; The bonus in percentage points of the crywolf fortress; negative while its penalty applies. A signed 16-bit integer (two's complement). |
| 8 | 2 | ShortLittleEndian |  | TotalBonus; The bonus in percentage points which the server adds to the success rate of the craftings, usually the sum of the others. A signed 16-bit integer (two's complement). Like on the server, a success rate of 0 or 100 percent is kept, and any other result stays between 1 and 100 percent. |