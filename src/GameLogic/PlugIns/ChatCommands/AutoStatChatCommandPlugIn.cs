// <copyright file="AutoStatChatCommandPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlugIns.ChatCommands;

using System.Runtime.InteropServices;
using MUnique.OpenMU.Interfaces;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// The chat command which adds the level up points automatically to a stat until it reaches a target value,
/// e.g. "/auto ene 1500". The available points are added right away and after each gained experience.
/// A target of 0 turns it off.
/// </summary>
[Guid("C6E1A9F3-7B24-4D58-9A0E-3F8B5D2C7E14")]
[PlugIn]
[Display(Name = nameof(PlugInResources.AutoStatChatCommandPlugIn_Name), Description = nameof(PlugInResources.AutoStatChatCommandPlugIn_Description), ResourceType = typeof(PlugInResources))]
[ChatCommandHelp(Command, typeof(Arguments), MinimumStatus)]
public class AutoStatChatCommandPlugIn : ChatCommandPlugInBase<AutoStatChatCommandPlugIn.Arguments>
{
    /// <summary>
    /// The command key, also used by the single stat commands like <c>/f auto 500</c>.
    /// </summary>
    internal const string Command = "/auto";

    private const CharacterStatus MinimumStatus = CharacterStatus.Normal;

    /// <inheritdoc />
    public override string Key => Command;

    /// <inheritdoc />
    public override CharacterStatus MinCharacterStatusRequirement => MinimumStatus;

    /// <inheritdoc />
    protected override async ValueTask DoHandleCommandAsync(Player player, Arguments arguments)
    {
        if (player.SelectedCharacter is null
            || await this.TryGetAttributeAsync(player, arguments.StatType).ConfigureAwait(false) is not { } attribute)
        {
            return;
        }

        var statName = new LocalizedString(attribute.Designation).GetTranslation(player.Culture);
        if (arguments.Target <= 0)
        {
            AutoStatPoints.RemoveTarget(player, attribute);
            await player.ShowLocalizedBlueMessageAsync(nameof(PlayerMessage.AutoStatTurnedOff), statName).ConfigureAwait(false);
            return;
        }

        var current = (int)player.Attributes![attribute];
        if (current >= arguments.Target)
        {
            await player.ShowLocalizedBlueMessageAsync(nameof(PlayerMessage.AutoStatAlreadyReached), statName, current, arguments.Target).ConfigureAwait(false);
            return;
        }

        AutoStatPoints.SetTarget(player, attribute, arguments.Target);
        await player.ShowLocalizedBlueMessageAsync(nameof(PlayerMessage.AutoStatTurnedOn), statName, arguments.Target).ConfigureAwait(false);
        await AutoStatPoints.DistributeAsync(player).ConfigureAwait(false);
    }

    /// <summary>
    /// Arguments for this command.
    /// </summary>
    public class Arguments : ArgumentsBase
    {
        /// <summary>
        /// Gets or sets the type of the stat.
        /// </summary>
        [ValidValues("str", "agi", "vit", "ene", "cmd")]
        public string? StatType { get; set; }

        /// <summary>
        /// Gets or sets the target value of the stat. 0 turns the automatic points off.
        /// </summary>
        public int Target { get; set; }
    }
}
