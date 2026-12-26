# C1 F4 01 - CastleHuntFeeInfoRequest (by client)

## Is sent when

The window of the guard of the Land of Trials was opened (custom extension).

## Causes the following actions on the server side

The server sends the entry fee of the Land of Trials and its limits (CastleHuntFeeInformation).

## Structure

| Index | Length | Data Type | Value | Description |
|-------|--------|-----------|-------|-------------|
| 0 | 1 |   Byte   | 0xC1  | [Packet type](PacketTypes.md) |
| 1 | 1 |    Byte   |   4   | Packet header - length of the packet |
| 2 | 1 |    Byte   | 0xF4  | Packet header - packet type identifier |
| 3 | 1 |    Byte   | 0x01  | Packet header - sub packet type identifier |