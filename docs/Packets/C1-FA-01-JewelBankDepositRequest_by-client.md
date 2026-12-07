# C1 FA 01 - JewelBankDepositRequest (by client)

## Is sent when

The player deposits jewels of the inventory into the jewel bank (custom extension).

## Causes the following actions on the server side

The server moves the jewels and their packs of the inventory into the jewel bank of the account and sends the balances (JewelBankBalances).

## Structure

| Index | Length | Data Type | Value | Description |
|-------|--------|-----------|-------|-------------|
| 0 | 1 |   Byte   | 0xC1  | [Packet type](PacketTypes.md) |
| 1 | 1 |    Byte   |   7   | Packet header - length of the packet |
| 2 | 1 |    Byte   | 0xFA  | Packet header - packet type identifier |
| 3 | 1 |    Byte   | 0x01  | Packet header - sub packet type identifier |
| 4 | 1 | Byte |  | JewelId; The id of the jewel in the configuration of the jewel bank. |
| 5 | 2 | ShortLittleEndian |  | Count; The maximum number of jewels to deposit; 0 deposits all of the inventory. A pack counts as the number of jewels it contains. |