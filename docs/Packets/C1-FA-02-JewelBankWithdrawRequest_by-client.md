# C1 FA 02 - JewelBankWithdrawRequest (by client)

## Is sent when

The player withdraws jewels of the jewel bank into the inventory (custom extension).

## Causes the following actions on the server side

The server creates the jewels in the inventory, as far as there is space, removes them from the jewel bank and sends the balances (JewelBankBalances).

## Structure

| Index | Length | Data Type | Value | Description |
|-------|--------|-----------|-------|-------------|
| 0 | 1 |   Byte   | 0xC1  | [Packet type](PacketTypes.md) |
| 1 | 1 |    Byte   |   8   | Packet header - length of the packet |
| 2 | 1 |    Byte   | 0xFA  | Packet header - packet type identifier |
| 3 | 1 |    Byte   | 0x02  | Packet header - sub packet type identifier |
| 4 | 1 | Byte |  | JewelId; The id of the jewel in the configuration of the jewel bank. |
| 5 | 2 | ShortLittleEndian |  | Count; The number of jewels to withdraw. |
| 7 | 1 | Boolean |  | AsPacks; If true, the jewels are withdrawn as packs of 30, 20 and 10 jewels, and the rest as single jewels. |