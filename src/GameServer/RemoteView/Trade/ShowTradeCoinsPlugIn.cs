// <copyright file="ShowTradeCoinsPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameServer.RemoteView.Trade;

using System.Runtime.InteropServices;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.GameLogic.Views.Trade;
using MUnique.OpenMU.GameServer.RemoteView.PlayerShop;
using MUnique.OpenMU.Network.Packets.ServerToClient;
using MUnique.OpenMU.Network.PlugIns;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// The default implementation of the <see cref="IShowTradeCoinsPlugIn"/> which is forwarding everything to the game client with specific data packets.
/// </summary>
[PlugIn]
[Display(Name = nameof(PlugInResources.ShowTradeCoinsPlugIn_Name), Description = nameof(PlugInResources.ShowTradeCoinsPlugIn_Description), ResourceType = typeof(PlugInResources))]
[Guid("D2A84C6E-5B17-4F39-9E08-71C3A6F4B825")]
[MinimumClient(106, 3, ClientLanguage.Invariant)]
public class ShowTradeCoinsPlugIn : IShowTradeCoinsPlugIn
{
    private readonly RemotePlayer _player;

    /// <summary>
    /// Initializes a new instance of the <see cref="ShowTradeCoinsPlugIn"/> class.
    /// </summary>
    /// <param name="player">The player.</param>
    public ShowTradeCoinsPlugIn(RemotePlayer player) => this._player = player;

    /// <inheritdoc/>
    public ValueTask ShowTradeCoinsAsync(bool isOwnOffer, CashShopCoinType coinType, int amount)
    {
        return this._player.Connection.SendTradeCoinsUpdateAsync(isOwnOffer, (uint)amount, PlayerShopPriceEncoding.GetPriceItemType(coinType));
    }
}
