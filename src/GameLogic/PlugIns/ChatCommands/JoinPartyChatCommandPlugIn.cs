// <copyright file="JoinPartyChatCommandPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlugIns.ChatCommands;

using System.Runtime.InteropServices;
using MUnique.OpenMU.GameLogic.PlayerActions.Party;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// The chat command which joins the party of the player which set the code with /setparty, without a party request.
/// </summary>
[Guid("E19B4C72-5D38-4A06-9F21-8C4D7A3E6B15")]
[PlugIn]
[Display(Name = nameof(PlugInResources.JoinPartyChatCommandPlugIn_Name), Description = nameof(PlugInResources.JoinPartyChatCommandPlugIn_Description), ResourceType = typeof(PlugInResources))]
[ChatCommandHelp(Command, typeof(Arguments), MinimumStatus)]
public class JoinPartyChatCommandPlugIn : ChatCommandPlugInBase<JoinPartyChatCommandPlugIn.Arguments>
{
    private const string Command = "/joinparty";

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
            return;
        }

        await new JoinPartyByCodeAction().JoinAsync(player, arguments.Code).ConfigureAwait(false);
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
