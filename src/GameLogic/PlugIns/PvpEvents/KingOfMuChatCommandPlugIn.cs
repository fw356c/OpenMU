// <copyright file="KingOfMuChatCommandPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlugIns.PvpEvents;

using System.Runtime.InteropServices;
using MUnique.OpenMU.GameLogic.PlugIns.ChatCommands;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// The chat command which takes the throne of the king of MU for the guild of the player.
/// </summary>
[Guid("6D2A8F4C-9B17-4E35-A6C1-3E8D5B2F7A91")]
[PlugIn]
[Display(Name = nameof(PlugInResources.KingOfMuChatCommandPlugIn_Name), Description = nameof(PlugInResources.KingOfMuChatCommandPlugIn_Description), ResourceType = typeof(PlugInResources))]
[ChatCommandHelp(Command, CharacterStatus.Normal)]
public class KingOfMuChatCommandPlugIn : IChatCommandPlugIn, IDisabledByDefault
{
    private const string Command = "/rei";

    /// <inheritdoc />
    public string Key => Command;

    /// <inheritdoc />
    public CharacterStatus MinCharacterStatusRequirement => CharacterStatus.Normal;

    /// <inheritdoc />
    public async ValueTask HandleCommandAsync(Player player, string command)
    {
        if (player.GameContext.PlugInManager.GetActivePlugInsOf<IPeriodicTaskPlugIn>().OfType<KingOfMuPlugIn>().FirstOrDefault() is { } plugIn)
        {
            await plugIn.TakeThroneAsync(player).ConfigureAwait(false);
        }
    }
}
