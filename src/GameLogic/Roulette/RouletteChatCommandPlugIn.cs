// <copyright file="RouletteChatCommandPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.Roulette;

using System.Runtime.InteropServices;
using MUnique.OpenMU.GameLogic.PlugIns.ChatCommands;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// The chat command which spins the roulette with one coin.
/// </summary>
[Guid("4F1C8A63-2E97-4B05-A3D8-7B6E1C9F2A54")]
[PlugIn]
[Display(Name = nameof(PlugInResources.RouletteChatCommandPlugIn_Name), Description = nameof(PlugInResources.RouletteChatCommandPlugIn_Description), ResourceType = typeof(PlugInResources))]
[ChatCommandHelp(Command)]
public class RouletteChatCommandPlugIn : IChatCommandPlugIn
{
    private const string Command = "/roleta";

    private readonly RouletteAction _action = new();

    /// <inheritdoc />
    public string Key => Command;

    /// <inheritdoc />
    public CharacterStatus MinCharacterStatusRequirement => CharacterStatus.Normal;

    /// <inheritdoc />
    public async ValueTask HandleCommandAsync(Player player, string command) => await this._action.OpenAsync(player).ConfigureAwait(false);
}
