# C2 FA 00 - JewelBankBalances (by server)

## Is sent when

The jewel bank was opened, or jewels were deposited or withdrawn (custom extension).

## Causes the following actions on the client side

The client shows the jewel bank window with the balances of the account.

## Structure

| Index | Length | Data Type | Value | Description |
|-------|--------|-----------|-------|-------------|
| 0 | 1 |   Byte   | 0xC2  | [Packet type](PacketTypes.md) |
| 1 | 2 |    Short   |      | Packet header - length of the packet |
| 3 | 1 |    Byte   | 0xFA  | Packet header - packet type identifier |
| 4 | 1 |    Byte   | 0x00  | Packet header - sub packet type identifier |
| 5 | 1 | Byte |  | JewelCount |
| 6 | JewelBalance.Length * JewelCount | Array of JewelBalance |  | Jewels |

### JewelBalance Structure

The balance of one jewel of the jewel bank.

Length: 10 Bytes

| Index | Length | Data Type | Value | Description |
|-------|--------|-----------|-------|-------------|
| 0 | 1 | Byte |  | JewelId; The id of the item, which is its position in the configuration of the item bank. |
| 1 | 1 | Byte |  | ItemGroup; The group of the item of the single jewel, so that the client can show its name and image. |
| 2 | 2 | ShortLittleEndian |  | ItemNumber; The number of the item of the single jewel. |
| 4 | 4 | IntegerLittleEndian |  | Amount; The number of jewels in the bank. |
| 8 | 1 | Boolean |  | HasPack; If true, the jewel can be withdrawn as packs. |
| 9 | 1 | Byte |  | ItemLevel; The level of the item, e.g. 12 for a box of kundun +5. |