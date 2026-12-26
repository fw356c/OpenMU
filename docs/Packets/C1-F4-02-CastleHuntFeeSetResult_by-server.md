# C1 F4 02 - CastleHuntFeeSetResult (by server)

## Is sent when

The guild master of the castle owner tried to set the entry fee of the Land of Trials (custom extension).

## Causes the following actions on the client side

The window of the guard shows the result.

## Structure

| Index | Length | Data Type | Value | Description |
|-------|--------|-----------|-------|-------------|
| 0 | 1 |   Byte   | 0xC1  | [Packet type](PacketTypes.md) |
| 1 | 1 |    Byte   |   5   | Packet header - length of the packet |
| 2 | 1 |    Byte   | 0xF4  | Packet header - packet type identifier |
| 3 | 1 |    Byte   | 0x02  | Packet header - sub packet type identifier |
| 4 | 1 | Byte |  | Result; 0 ok, 1 not the guild master of the castle owner, 2 invalid or over a limit, 3 item not allowed, 4 feature disabled. |