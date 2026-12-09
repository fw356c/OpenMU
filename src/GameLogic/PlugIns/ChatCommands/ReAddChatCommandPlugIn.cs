// <copyright file="ReAddChatCommandPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlugIns.ChatCommands;

using System.Runtime.InteropServices;
using MUnique.OpenMU.GameLogic.Attributes;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// The chat command which gives back the points of the stats: each stat goes back to the initial value of the class, and
/// the difference becomes level up points again. The command of a dark lord keeps its value, if configured.
/// </summary>
[Guid("8E3B1D6F-2A47-4C95-B1E8-6F2D4A9C3B57")]
[PlugIn]
[Display(Name = nameof(PlugInResources.ReAddChatCommandPlugIn_Name), Description = nameof(PlugInResources.ReAddChatCommandPlugIn_Description), ResourceType = typeof(PlugInResources))]
[ChatCommandHelp(Command, typeof(Arguments), MinimumStatus)]
public class ReAddChatCommandPlugIn : ChatCommandPlugInBase<ReAddChatCommandPlugIn.Arguments>, ISupportCustomConfiguration<ReAddConfiguration>, ISupportDefaultCustomConfiguration, IDisabledByDefault
{
    private const string Command = "/readd";

    private const CharacterStatus MinimumStatus = CharacterStatus.Normal;

    /// <summary>
    /// Gets or sets the configuration.
    /// </summary>
    public ReAddConfiguration? Configuration { get; set; }

    /// <inheritdoc />
    public override string Key => Command;

    /// <inheritdoc />
    public override CharacterStatus MinCharacterStatusRequirement => MinimumStatus;

    /// <inheritdoc />
    public object CreateDefaultConfig() => new ReAddConfiguration();

    /// <inheritdoc />
    protected override async ValueTask DoHandleCommandAsync(Player player, Arguments arguments)
    {
        if (player.SelectedCharacter is not { CharacterClass: { } characterClass } character || player.Attributes is not { } attributes)
        {
            return;
        }

        if (!player.IsAlive || player.CurrentMiniGame is not null || player.ShopStorage?.StoreOpen is true
            || player.PlayerState.CurrentState != PlayerState.EnteredWorld)
        {
            await player.ShowLocalizedBlueMessageAsync(nameof(PlayerMessage.ReAddNotPossibleNow)).ConfigureAwait(false);
            return;
        }

        var configuration = this.Configuration ??= new ReAddConfiguration();
        var stats = characterClass.StatAttributes
            .Where(s => s.IncreasableByPlayer && s.Attribute is not null)
            .Where(s => !configuration.KeepCommand || s.Attribute != Stats.BaseLeadership)
            .ToList();
        var points = stats.Sum(s => Math.Max(0, (int)attributes[s.Attribute!] - (int)s.BaseValue));
        if (points == 0)
        {
            await player.ShowLocalizedBlueMessageAsync(nameof(PlayerMessage.ReAddNothingToGiveBack)).ConfigureAwait(false);
            return;
        }

        if (configuration.MoneyCost > 0 && !player.TryRemoveMoney(configuration.MoneyCost))
        {
            await player.ShowLocalizedBlueMessageAsync(nameof(PlayerMessage.ReAddNotEnoughMoney), configuration.MoneyCost).ConfigureAwait(false);
            return;
        }

        foreach (var stat in stats)
        {
            attributes[stat.Attribute!] = stat.BaseValue;
        }

        character.LevelUpPoints += points;

        // Otherwise, the automatic points would be added again with the next experience.
        AutoStatPoints.RemoveAllTargets(player);

        await CharacterStatsClientUpdate.UpdateAsync(player).ConfigureAwait(false);
        await player.ShowLocalizedBlueMessageAsync(nameof(PlayerMessage.ReAddDone), points).ConfigureAwait(false);
    }

    /// <summary>
    /// Arguments for this command.
    /// </summary>
    public class Arguments : ArgumentsBase
    {
    }
}
