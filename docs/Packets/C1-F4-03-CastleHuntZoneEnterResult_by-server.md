# C1 F4 03 - CastleHuntZoneEnterResult (by server)

## Is sent when

The player tried to enter the Land of Trials (custom extension).

## Causes the following actions on the client side

The window of the guard shows why the player could not enter; on success, the player is warped.

## Structure

| Index | Length | Data Type | Value | Description |
|-------|--------|-----------|-------|-------------|
| 0 | 1 |   Byte   | 0xC1  | [Packet type](PacketTypes.md) |
| 1 | 1 |    Byte   |   5   | Packet header - length of the packet |
| 2 | 1 |    Byte   | 0xF4  | Packet header - packet type identifier |
| 3 | 1 |    Byte   | 0x03  | Packet header - sub packet type identifier |
| 4 | 1 | Byte |  | Result; 0 ok, 1 closed to others, 2 not enough zen, 3 not enough coins, 4 missing items, 5 the fee changed, 6 other. |