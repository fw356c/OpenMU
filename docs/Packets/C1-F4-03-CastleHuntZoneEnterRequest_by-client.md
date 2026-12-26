# C1 F4 03 - CastleHuntZoneEnterRequest (by client)

## Is sent when

The player wants to enter the Land of Trials in the window of its guard (custom extension).

## Causes the following actions on the server side

The server charges the entry fee, if it's still the shown version, and warps the player into the Land of Trials. It answers with CastleHuntZoneEnterResult.

## Structure

| Index | Length | Data Type | Value | Description |
|-------|--------|-----------|-------|-------------|
| 0 | 1 |   Byte   | 0xC1  | [Packet type](PacketTypes.md) |
| 1 | 1 |    Byte   |   8   | Packet header - length of the packet |
| 2 | 1 |    Byte   | 0xF4  | Packet header - packet type identifier |
| 3 | 1 |    Byte   | 0x03  | Packet header - sub packet type identifier |
| 4 | 4 | IntegerLittleEndian |  | FeeVersion; The version of the fee which the client showed. |