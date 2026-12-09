// <copyright file="ArenaChatCommandPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlugIns.PvpEvents;

using System.Runtime.InteropServices;
using MUnique.OpenMU.GameLogic.PlugIns.ChatCommands;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// The chat command which registers the player for the survivor arena (/arena) while it's announced.
/// </summary>
[Guid("A8D5E2F1-6C39-4B7A-8E14-3F9B2D6C1A58")]
[PlugIn]
[Display(Name = nameof(PlugInResources.ArenaChatCommandPlugIn_Name), Description = nameof(PlugInResources.ArenaChatCommandPlugIn_Description), ResourceType = typeof(PlugInResources))]
[ChatCommandHelp(Command, CharacterStatus.Normal)]
public class ArenaChatCommandPlugIn : IChatCommandPlugIn, IDisabledByDefault
{
    /// <summary>
    /// The command of the survivor arena.
    /// </summary>
    internal const string Command = "/arena";

    /// <summary>
    /// The command of the class arenas.
    /// </summary>
    internal const string ClassArenaCommand = "/arenaclasse";

    /// <inheritdoc />
    public virtual string Key => Command;

    /// <inheritdoc />
    public CharacterStatus MinCharacterStatusRequirement => CharacterStatus.Normal;

    /// <inheritdoc />
    public async ValueTask HandleCommandAsync(Player player, string command)
    {
        var plugIn = player.GameContext.PlugInManager.GetActivePlugInsOf<IPeriodicTaskPlugIn>()
            .OfType<ArenaPlugIn>()
            .FirstOrDefault(p => p.JoinCommand == this.Key);
        if (plugIn is not null)
        {
            await plugIn.RegisterAsync(player).ConfigureAwait(false);
        }
    }
}
