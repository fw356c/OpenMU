// <copyright file="WarpChatCommandPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlugIns.ChatCommands;

using System.Runtime.InteropServices;
using MUnique.OpenMU.GameLogic.PlugIns.ChatCommands.Arguments;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// The chat command "/warp", which works like "/move".
/// </summary>
/// <remarks>
/// The move window (key M) of the 1.02c client (season 2) sends a chat message like "/warp Noria" instead of a warp packet.
/// </remarks>
[Guid("5B8E2F14-9C3D-4A71-B6E0-3D7A9F1C2E85")]
[PlugIn]
[Display(Name = nameof(PlugInResources.WarpChatCommandPlugIn_Name), Description = nameof(PlugInResources.WarpChatCommandPlugIn_Description), ResourceType = typeof(PlugInResources))]
[ChatCommandHelp(Command, typeof(MoveChatCommandArgs), CharacterStatus.Normal)]
public class WarpChatCommandPlugIn : MoveChatCommandPlugIn
{
    private const string Command = "/warp";

    /// <inheritdoc />
    public override string Key => Command;
}
