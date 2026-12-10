// <copyright file="StartInvasionChatCommandPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlugIns.InvasionEvents;

using System.Runtime.InteropServices;
using MUnique.OpenMU.GameLogic.PlugIns.ChatCommands;
using MUnique.OpenMU.GameLogic.PlugIns.PeriodicTasks;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// A chat command of the game masters which starts the active invasions now, or the one whose name contains the argument,
/// e.g. "/startinvasion golden".
/// </summary>
[Guid("D41B8E63-9A27-4C5F-B3E8-1F6A2C9D7E40")]
[PlugIn]
[Display(Name = nameof(PlugInResources.StartInvasionChatCommandPlugIn_Name), Description = nameof(PlugInResources.StartInvasionChatCommandPlugIn_Description), ResourceType = typeof(PlugInResources))]
[ChatCommandHelp(Command, CharacterStatus.GameMaster)]
public class StartInvasionChatCommandPlugIn : IChatCommandPlugIn
{
    private const string Command = "/startinvasion";

    /// <inheritdoc />
    public string Key => Command;

    /// <inheritdoc/>
    public CharacterStatus MinCharacterStatusRequirement => CharacterStatus.GameMaster;

    /// <inheritdoc />
    public async ValueTask HandleCommandAsync(Player player, string command)
    {
        var filter = command.Length > Command.Length ? command[Command.Length..].Trim() : string.Empty;
        var invasions = player.GameContext.PlugInManager.GetActivePlugInsOf<IPeriodicTaskPlugIn>()
            .OfType<IInvasionStatusSource>()
            .Where(plugIn => filter.Length == 0 || plugIn.GetType().Name.Contains(filter, StringComparison.OrdinalIgnoreCase))
            .ToList();
        if (invasions.Count == 0)
        {
            await player.ShowLocalizedBlueMessageAsync(nameof(PlayerMessage.MiniGameNotConfigured)).ConfigureAwait(false);
            return;
        }

        foreach (var invasion in invasions)
        {
            invasion.ForceStart();
            await player.ShowLocalizedBlueMessageAsync(nameof(PlayerMessage.MiniGameForceStartInitiatedFormat), UpcomingEvents.GetName(invasion.GetType(), player.Culture)).ConfigureAwait(false);
        }
    }
}
