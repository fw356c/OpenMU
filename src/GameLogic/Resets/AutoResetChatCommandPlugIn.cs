// <copyright file="AutoResetChatCommandPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.Resets;

using System.Runtime.InteropServices;
using MUnique.OpenMU.GameLogic.PlugIns.ChatCommands;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// The chat command which turns the automatic reset of the character on or off.
/// When it's on, the character is reset when it reaches the required level.
/// </summary>
[Guid("B4D82E6F-1A37-4C95-8E0B-5F2A7C9D3E61")]
[PlugIn]
[Display(Name = nameof(PlugInResources.AutoResetChatCommandPlugIn_Name), Description = nameof(PlugInResources.AutoResetChatCommandPlugIn_Description), ResourceType = typeof(PlugInResources))]
[ChatCommandHelp(Command)]
public class AutoResetChatCommandPlugIn : IChatCommandPlugIn
{
    private const string Command = "/autoreset";

    /// <inheritdoc />
    public string Key => Command;

    /// <inheritdoc />
    public CharacterStatus MinCharacterStatusRequirement => CharacterStatus.Normal;

    /// <inheritdoc />
    public async ValueTask HandleCommandAsync(Player player, string command)
    {
        if (player.SelectedCharacter is null)
        {
            return;
        }

        if (!AutoReset.Toggle(player))
        {
            await player.ShowLocalizedBlueMessageAsync(nameof(PlayerMessage.AutoResetTurnedOff)).ConfigureAwait(false);
            return;
        }

        var requiredLevel = player.GameContext.FeaturePlugIns.GetPlugIn<ResetFeaturePlugIn>()?.Configuration?.RequiredLevel ?? 0;
        await player.ShowLocalizedBlueMessageAsync(nameof(PlayerMessage.AutoResetTurnedOn), requiredLevel).ConfigureAwait(false);
        await AutoReset.TryResetAsync(player).ConfigureAwait(false);
    }
}
