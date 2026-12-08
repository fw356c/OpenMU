// <copyright file="JewelBankChatCommandPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.JewelBank;

using System.Runtime.InteropServices;
using MUnique.OpenMU.GameLogic.PlugIns.ChatCommands;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// The chat command which opens the jewel bank. The open source client shows its window with the balances.
/// </summary>
[Guid("9C4E2A71-3B85-4F16-A0D9-6E2B8C5F1A37")]
[PlugIn]
[Display(Name = nameof(PlugInResources.JewelBankChatCommandPlugIn_Name), Description = nameof(PlugInResources.JewelBankChatCommandPlugIn_Description), ResourceType = typeof(PlugInResources))]
[ChatCommandHelp(Command)]
public class JewelBankChatCommandPlugIn : IChatCommandPlugIn
{
    private const string Command = "/bau";

    private readonly JewelBankAction _action = new();

    /// <inheritdoc />
    public string Key => Command;

    /// <inheritdoc />
    public CharacterStatus MinCharacterStatusRequirement => CharacterStatus.Normal;

    /// <inheritdoc />
    public ValueTask HandleCommandAsync(Player player, string command) => this._action.OpenAsync(player);
}
