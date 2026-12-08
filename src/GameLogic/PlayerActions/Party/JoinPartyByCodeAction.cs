// <copyright file="JoinPartyByCodeAction.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlayerActions.Party;

/// <summary>
/// Lets a player join the party of the player which set a code with /setparty, without a party request.
/// </summary>
public class JoinPartyByCodeAction
{
    /// <summary>
    /// Joins the party of the player which set the code. If that player has no party yet, it's created with both.
    /// </summary>
    /// <param name="player">The player which joins.</param>
    /// <param name="code">The code.</param>
    /// <returns><c>true</c>, if the player joined.</returns>
    public async ValueTask<bool> JoinAsync(Player player, string code)
    {
        if (PartyCodes.GetOwner(code) is not { } owner || owner == player)
        {
            await player.ShowLocalizedBlueMessageAsync(nameof(PlayerMessage.PartyCodeNotFound), code).ConfigureAwait(false);
            return false;
        }

        if (player.Party is not null)
        {
            await player.ShowLocalizedBlueMessageAsync(nameof(PlayerMessage.PartyCodeAlreadyInParty)).ConfigureAwait(false);
            return false;
        }

        if (player.CurrentMiniGame?.Definition.AllowParty is false || owner.CurrentMiniGame?.Definition.AllowParty is false)
        {
            await player.ShowLocalizedBlueMessageAsync(nameof(PlayerMessage.PartyNotPossibleDuringEvent)).ConfigureAwait(false);
            return false;
        }

        if (await PartyRequestAction.IsPartyDeniedAsync(owner, player).ConfigureAwait(false))
        {
            return false;
        }

        if (owner.Party is { } party)
        {
            if (party.PartyList.Count >= party.MaxPartySize || !await party.AddAsync(player).ConfigureAwait(false))
            {
                await player.ShowLocalizedBlueMessageAsync(nameof(PlayerMessage.PartyCodePartyFull)).ConfigureAwait(false);
                return false;
            }

            return true;
        }

        var newParty = player.GameContext.PartyManager.CreateParty();
        return await newParty.AddAsync(owner).ConfigureAwait(false)
               && await newParty.AddAsync(player).ConfigureAwait(false);
    }
}
