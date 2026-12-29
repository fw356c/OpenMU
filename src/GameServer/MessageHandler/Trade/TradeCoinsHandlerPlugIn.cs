// <copyright file="TradeCoinsHandlerPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameServer.MessageHandler.Trade;

using System.Runtime.InteropServices;
using MUnique.OpenMU.GameLogic;
using MUnique.OpenMU.GameLogic.PlayerActions.Trade;
using MUnique.OpenMU.GameServer.RemoteView.PlayerShop;
using MUnique.OpenMU.Network.Packets.ClientToServer;
using MUnique.OpenMU.Network.PlugIns;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// Handles the packets which offer account coins in a trade.
/// </summary>
[PlugIn]
[Display(Name = nameof(PlugInResources.TradeCoinsHandlerPlugIn_Name), Description = nameof(PlugInResources.TradeCoinsHandlerPlugIn_Description), ResourceType = typeof(PlugInResources))]
[Guid("6B1F0D7A-93C4-4E52-8A6D-2C7E5B90F314")]
[MinimumClient(106, 3, ClientLanguage.Invariant)]
internal class TradeCoinsHandlerPlugIn : IPacketHandlerPlugIn
{
    private readonly TradeCoinsAction _tradeCoinsAction = new();

    /// <inheritdoc/>
    public bool IsEncryptionExpected => false;

    /// <inheritdoc/>
    public byte Key => SetTradeCoins.Code;

    /// <inheritdoc/>
    public async ValueTask HandlePacketAsync(Player player, Memory<byte> packet)
    {
        if (packet.Length < SetTradeCoins.Length)
        {
            return;
        }

        SetTradeCoins message = packet;
        if (PlayerShopPriceEncoding.GetCoinType(message.CoinType) is { } coinType)
        {
            await this._tradeCoinsAction.OfferCoinsAsync(player, coinType, message.Amount).ConfigureAwait(false);
        }
    }
}
