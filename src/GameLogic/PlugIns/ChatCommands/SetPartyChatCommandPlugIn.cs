// <copyright file="SetPartyChatCommandPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlugIns.ChatCommands;

using System.Runtime.InteropServices;
using MUnique.OpenMU.GameLogic.PlayerActions.Party;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// The chat command which sets a code, with which other players join the party of the player by /joinparty, without a party request.
/// </summary>
[Guid("6A2D9F41-8C53-4E17-B0A6-3D5E9C1F7B82")]
[PlugIn]
[Display(Name = nameof(PlugInResources.SetPartyChatCommandPlugIn_Name), Description = nameof(PlugInResources.SetPartyChatCommandPlugIn_Description), ResourceType = typeof(PlugInResources))]
[ChatCommandHelp(Command, typeof(Arguments), MinimumStatus)]
public class SetPartyChatCommandPlugIn : ChatCommandPlugInBase<SetPartyChatCommandPlugIn.Arguments>
{
    private const string Command = "/setparty";

    private const CharacterStatus MinimumStatus = CharacterStatus.Normal;

    /// <inheritdoc />
    public override string Key => Command;

    /// <inheritdoc />
    public override CharacterStatus MinCharacterStatusRequirement => MinimumStatus;

    /// <inheritdoc />
    protected override async ValueTask DoHandleCommandAsync(Player player, Arguments arguments)
    {
        if (string.IsNullOrWhiteSpace(arguments.Code))
        {
            PartyCodes.RemoveCodesOf(player);
            await player.ShowLocalizedBlueMessageAsync(nameof(PlayerMessage.PartyCodeRemoved)).ConfigureAwait(false);
            return;
        }

        if (!PartyCodes.TrySetCode(player, arguments.Code))
        {
            await player.ShowLocalizedBlueMessageAsync(nameof(PlayerMessage.PartyCodeInUse), arguments.Code).ConfigureAwait(false);
            return;
        }

        await player.ShowLocalizedBlueMessageAsync(nameof(PlayerMessage.PartyCodeSet), arguments.Code).ConfigureAwait(false);
    }

    /// <summary>
    /// Arguments for this command.
    /// </summary>
    public class Arguments : ArgumentsBase
    {
        /// <summary>
        /// Gets or sets the code of the party.
        /// </summary>
        public string? Code { get; set; }
    }
}
