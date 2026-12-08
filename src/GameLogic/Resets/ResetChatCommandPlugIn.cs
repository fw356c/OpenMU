// <copyright file="ResetChatCommandPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.Resets;

using System.Runtime.InteropServices;
using System.Globalization;
using MUnique.OpenMU.AttributeSystem;
using MUnique.OpenMU.GameLogic.Attributes;
using MUnique.OpenMU.GameLogic.PlugIns.ChatCommands;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// A chat command plugin which handles reset command.
/// </summary>
/// <seealso cref="MUnique.OpenMU.GameLogic.PlugIns.ChatCommands.IChatCommandPlugIn" />
[Guid("90B35404-AADE-4F22-B5D2-4CD59B8BB4C8")]
[PlugIn]
[Display(Name = nameof(PlugInResources.ResetChatCommandPlugIn_Name), Description = nameof(PlugInResources.ResetChatCommandPlugIn_Description), ResourceType = typeof(PlugInResources))]
[ChatCommandHelp(Command)]
public class ResetChatCommandPlugIn : IChatCommandPlugIn
{
    private const string Command = "/reset";

    /// <inheritdoc />
    public string Key => Command;

    /// <inheritdoc />
    public CharacterStatus MinCharacterStatusRequirement => CharacterStatus.Normal;

    /// <summary>
    /// The stats of the arguments of /reset auto, in their order.
    /// </summary>
    private static readonly AttributeDefinition[] AutoStats =
    [
        Stats.BaseStrength,
        Stats.BaseAgility,
        Stats.BaseVitality,
        Stats.BaseEnergy,
        Stats.BaseLeadership,
    ];

    /// <inheritdoc />
    public async ValueTask HandleCommandAsync(Player player, string command)
    {
        var arguments = command.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (arguments.Length >= 2 && arguments[1].Equals("auto", StringComparison.OrdinalIgnoreCase))
        {
            await HandleAutoResetAsync(player, arguments[2..]).ConfigureAwait(false);
            return;
        }

        var resetAction = new ResetCharacterAction(player);
        await resetAction.ResetCharacterAsync().ConfigureAwait(false);
    }

    /// <summary>
    /// Handles "/reset auto str agi vit ene [cmd]": turns on the automatic reset and sets the targets of the automatic
    /// points, which replace the ones of /auto; "/reset auto off" turns both off.
    /// </summary>
    private static async ValueTask HandleAutoResetAsync(Player player, string[] arguments)
    {
        if (player.SelectedCharacter is null)
        {
            return;
        }

        if (arguments is [var single] && single.Equals("off", StringComparison.OrdinalIgnoreCase))
        {
            AutoReset.SetEnabled(player, false);
            AutoStatPoints.RemoveAllTargets(player);
            await player.ShowLocalizedBlueMessageAsync(nameof(PlayerMessage.AutoResetTurnedOff)).ConfigureAwait(false);
            return;
        }

        var targets = new int[arguments.Length];
        if (arguments.Length < 4 || arguments.Length > AutoStats.Length
            || arguments.Where((a, i) => !int.TryParse(a, NumberStyles.Integer, CultureInfo.InvariantCulture, out targets[i]) || targets[i] < 0).Any())
        {
            await player.ShowLocalizedBlueMessageAsync(nameof(PlayerMessage.ResetAutoUsage)).ConfigureAwait(false);
            return;
        }

        AutoStatPoints.RemoveAllTargets(player);
        for (var i = 0; i < targets.Length; i++)
        {
            AutoStatPoints.SetTarget(player, AutoStats[i], targets[i]);
        }

        AutoReset.SetEnabled(player, true);
        var requiredLevel = player.GameContext.FeaturePlugIns.GetPlugIn<ResetFeaturePlugIn>()?.Configuration?.RequiredLevel ?? 0;
        await player.ShowLocalizedBlueMessageAsync(nameof(PlayerMessage.ResetAutoTurnedOn), requiredLevel, string.Join(" / ", targets)).ConfigureAwait(false);
        await AutoStatPoints.DistributeAsync(player).ConfigureAwait(false);
        await AutoReset.TryResetAsync(player).ConfigureAwait(false);
    }
}