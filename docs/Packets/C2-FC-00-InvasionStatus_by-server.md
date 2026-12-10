# C2 FC 00 - InvasionStatus (by server)

## Is sent when

The client asked for the status of the invasions (custom extension).

## Causes the following actions on the client side

The client shows the monsters of the running invasions with how many of them are alive; none, if no invasion runs.

## Structure

| Index | Length | Data Type | Value | Description |
|-------|--------|-----------|-------|-------------|
| 0 | 1 |   Byte   | 0xC2  | [Packet type](PacketTypes.md) |
| 1 | 2 |    Short   |      | Packet header - length of the packet |
| 3 | 1 |    Byte   | 0xFC  | Packet header - packet type identifier |
| 4 | 1 |    Byte   | 0x00  | Packet header - sub packet type identifier |
| 5 | 1 | Byte |  | MonsterCount |
| 6 | InvasionMonster.Length * MonsterCount | Array of InvasionMonster |  | Monsters |

### InvasionMonster Structure

The monsters of one kind which an invasion spawned on one map.

Length: 40 Bytes

| Index | Length | Data Type | Value | Description |
|-------|--------|-----------|-------|-------------|
| 0 | 32 | String |  | Invasion; The name of the invasion, in the language of the player. |
| 32 | 2 | ShortLittleEndian |  | MapNumber |
| 34 | 2 | ShortLittleEndian |  | MonsterNumber |
| 36 | 2 | ShortLittleEndian |  | Alive; How many of them are alive. |
| 38 | 2 | ShortLittleEndian |  | Total; How many of them were spawned. |