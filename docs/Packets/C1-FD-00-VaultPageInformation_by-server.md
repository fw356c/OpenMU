# C1 FD 00 - VaultPageInformation (by server)

## Is sent when

The vault was opened or its page was switched (custom extension).

## Causes the following actions on the client side

The client shows the number of the page and the page count in the vault window, with the arrows to switch the page.

## Structure

| Index | Length | Data Type | Value | Description |
|-------|--------|-----------|-------|-------------|
| 0 | 1 |   Byte   | 0xC1  | [Packet type](PacketTypes.md) |
| 1 | 1 |    Byte   |   7   | Packet header - length of the packet |
| 2 | 1 |    Byte   | 0xFD  | Packet header - packet type identifier |
| 3 | 1 |    Byte   | 0x00  | Packet header - sub packet type identifier |
| 4 | 1 | Byte |  | Page; The number of the opened page, starting at 1. |
| 5 | 1 | Byte |  | PageCount; The number of pages which can be opened, including those which only allow to withdraw items. |
| 6 | 1 | Byte |  | UsablePageCount; The number of pages which allow to store items; the pages above only allow to withdraw items. |
