// <copyright file="TeamVsTeamChatCommandPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlugIns.PvpEvents;

using System.Runtime.InteropServices;
using MUnique.OpenMU.GameLogic.PlugIns.ChatCommands;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// The chat command which registers the player for the team vs team event while it's announced.
/// </summary>
[Guid("C5F2A9D7-3B18-4E64-9D27-8A1F6C3B5E92")]
[PlugIn]
[Display(Name = nameof(PlugInResources.TeamVsTeamChatCommandPlugIn_Name), Description = nameof(PlugInResources.TeamVsTeamChatCommandPlugIn_Description), ResourceType = typeof(PlugInResources))]
[ChatCommandHelp(Command, CharacterStatus.Normal)]
public class TeamVsTeamChatCommandPlugIn : IChatCommandPlugIn, IDisabledByDefault
{
    /// <summary>
    /// The command.
    /// </summary>
    internal const string Command = "/tvt";

    /// <inheritdoc />
    public string Key => Command;

    /// <inheritdoc />
    public CharacterStatus MinCharacterStatusRequirement => CharacterStatus.Normal;

    /// <inheritdoc />
    public async ValueTask HandleCommandAsync(Player player, string command)
    {
        if (player.GameContext.PlugInManager.GetActivePlugInsOf<IPeriodicTaskPlugIn>().OfType<TeamVsTeamPlugIn>().FirstOrDefault() is { } plugIn)
        {
            await plugIn.RegisterAsync(player).ConfigureAwait(false);
        }
    }
}
