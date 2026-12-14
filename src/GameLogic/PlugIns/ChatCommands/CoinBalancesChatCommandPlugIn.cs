// <copyright file="CoinBalancesChatCommandPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlugIns.ChatCommands;

using System.Runtime.InteropServices;
using MUnique.OpenMU.GameLogic.CoinBalances;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// The chat command which shows the coins of the account: WCoin C, WCoin P and goblin points.
/// </summary>
[Guid("E2A86F14-9C37-4B5D-8F01-6D3B4A7C2E95")]
[PlugIn]
[Display(Name = nameof(PlugInResources.CoinBalancesChatCommandPlugIn_Name), Description = nameof(PlugInResources.CoinBalancesChatCommandPlugIn_Description), ResourceType = typeof(PlugInResources))]
[ChatCommandHelp(Command, typeof(Arguments), MinimumStatus)]
public class CoinBalancesChatCommandPlugIn : ChatCommandPlugInBase<CoinBalancesChatCommandPlugIn.Arguments>
{
    private const string Command = "/saldo";

    private const CharacterStatus MinimumStatus = CharacterStatus.Normal;

    /// <inheritdoc />
    public override string Key => Command;

    /// <inheritdoc />
    public override CharacterStatus MinCharacterStatusRequirement => MinimumStatus;

    /// <inheritdoc />
    protected override async ValueTask DoHandleCommandAsync(Player player, Arguments arguments)
    {
        if (player.Account is not { } account)
        {
            return;
        }

        await player.ShowLocalizedBlueMessageAsync(nameof(PlayerMessage.CoinBalances), account.WCoinC, account.WCoinP, account.GoblinPoints).ConfigureAwait(false);
        await player.ShowCoinBalancesAsync().ConfigureAwait(false);
    }

    /// <summary>
    /// The arguments of this command, which has none.
    /// </summary>
    public class Arguments : ArgumentsBase
    {
    }
}
