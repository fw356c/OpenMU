# C2 13 - AddNpcsToScopeSeason2 (by server)

## Is sent when

One or more NPCs got into the observed scope of the player. This is the variant for season 2 clients (1.02c).

## Causes the following actions on the client side

The client adds the NPCs to the shown map.

## Structure

| Index | Length | Data Type | Value | Description |
|-------|--------|-----------|-------|-------------|
| 0 | 1 |   Byte   | 0xC2  | [Packet type](PacketTypes.md) |
| 1 | 2 |    Short   |      | Packet header - length of the packet |
| 3 | 1 |    Byte   | 0x13  | Packet header - packet type identifier |
| 4 | 1 | Byte |  | NpcCount |
| 5 | NpcData.Length * NpcCount | Array of NpcData |  | NPCs |

### NpcData Structure

Contains the data of an NPC. The effects are sent as flags of a 4-byte state field. Like the original server, the structure is aligned to 4 bytes, so there are 3 unused bytes at the end.

Length: 16 Bytes

| Index | Length | Data Type | Value | Description |
|-------|--------|-----------|-------|-------------|
| 0 | 2 | ShortBigEndian |  | Id |
| 2 | 2 | ShortBigEndian |  | TypeNumber |
| 4 << 0 | 1 bit | Boolean |  | IsPoisoned |
| 4 << 1 | 1 bit | Boolean |  | IsIced |
| 4 << 2 | 1 bit | Boolean |  | IsDamageBuffed |
| 4 << 3 | 1 bit | Boolean |  | IsDefenseBuffed |
| 8 | 1 | Byte |  | CurrentPositionX |
| 9 | 1 | Byte |  | CurrentPositionY |
| 10 | 1 | Byte |  | TargetPositionX |
| 11 | 1 | Byte |  | TargetPositionY |
| 12 | 4 bit | Byte |  | Rotation |