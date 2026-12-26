# C2 F4 01 - CastleHuntFeeInformation (by server)

## Is sent when

The client requested the entry fee of the Land of Trials, or its guild master changed it (custom extension).

## Causes the following actions on the client side

The window of the guard shows the fee; for the guild master of the castle owner, the fields to change it within the limits.

## Structure

| Index | Length | Data Type | Value | Description |
|-------|--------|-----------|-------|-------------|
| 0 | 1 |   Byte   | 0xC2  | [Packet type](PacketTypes.md) |
| 1 | 2 |    Short   |      | Packet header - length of the packet |
| 3 | 1 |    Byte   | 0xF4  | Packet header - packet type identifier |
| 4 | 1 |    Byte   | 0x01  | Packet header - sub packet type identifier |
| 5 | 1 | Boolean |  | IsOwnerGuildMaster |
| 6 | 1 | Boolean |  | IsExempt; If true, the player belongs to the guild or alliance of the castle owner and enters for free. |
| 7 | 1 | Boolean |  | OpenToOthers |
| 8 | 4 | IntegerLittleEndian |  | FeeVersion |
| 12 | 1 | Byte |  | EnabledCoinMask; A bit per coin type which can be asked for: bit 0 zen, bit 1 WCoin (C), bit 2 WCoin (P), bit 3 goblin points. |
| 13 | 4 | IntegerLittleEndian |  | Zen |
| 17 | 4 | IntegerLittleEndian |  | WCoinC |
| 21 | 4 | IntegerLittleEndian |  | WCoinP |
| 25 | 4 | IntegerLittleEndian |  | GoblinPoints |
| 29 | 4 | IntegerLittleEndian |  | MaximumZen |
| 33 | 4 | IntegerLittleEndian |  | MaximumWCoinC |
| 37 | 4 | IntegerLittleEndian |  | MaximumWCoinP |
| 41 | 4 | IntegerLittleEndian |  | MaximumGoblinPoints |
| 45 | 1 | Byte |  | FeeItemCount; The number of valid entries of FeeItems, up to 4. |
| 46 | 20 | Binary |  | FeeItems; Always 4 entries of 5 bytes: group (byte), number (short, little endian), level (byte) and quantity (byte). Entries above FeeItemCount are zero. |
| 66 | 1 | Byte |  | AllowedItemCount |
| 67 | CastleHuntFeeAllowedItem.Length * AllowedItemCount | Array of CastleHuntFeeAllowedItem |  | AllowedItems |

### CastleHuntFeeAllowedItem Structure

An item which the castle owner may ask for, with the highest quantity.

Length: 5 Bytes

| Index | Length | Data Type | Value | Description |
|-------|--------|-----------|-------|-------------|
| 0 | 1 | Byte |  | ItemGroup |
| 1 | 2 | ShortLittleEndian |  | ItemNumber |
| 3 | 1 | Byte |  | ItemLevel |
| 4 | 1 | Byte |  | MaximumQuantity |