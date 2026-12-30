// <copyright file="DailyRewardChatCommandPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlugIns.DailyReward;

using System.Runtime.InteropServices;
using MUnique.OpenMU.AttributeSystem;
using MUnique.OpenMU.GameLogic.Attributes;
using MUnique.OpenMU.GameLogic.PlugIns.ChatCommands;
using MUnique.OpenMU.GameLogic.Rewards;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// The chat command which gives the reward of the day once per day and account, e.g. a jewel of bless.
/// </summary>
[Guid("5A8D2C46-9E13-4B7F-A2C5-1D6E9B3F8A27")]
[PlugIn]
[Display(Name = nameof(PlugInResources.DailyRewardChatCommandPlugIn_Name), Description = nameof(PlugInResources.DailyRewardChatCommandPlugIn_Description), ResourceType = typeof(PlugInResources))]
[ChatCommandHelp(Command, typeof(Arguments), MinimumStatus)]
public class DailyRewardChatCommandPlugIn : ChatCommandPlugInBase<DailyRewardChatCommandPlugIn.Arguments>, ISupportCustomConfiguration<DailyRewardConfiguration>, ISupportDefaultCustomConfiguration, IDisabledByDefault
{
    private const string Command = "/recompensa";

    private const CharacterStatus MinimumStatus = CharacterStatus.Normal;

    private static readonly DateTime FirstDay = new(2000, 1, 1, 0, 0, 0, DateTimeKind.Unspecified);

    /// <summary>
    /// Gets or sets the configuration.
    /// </summary>
    public DailyRewardConfiguration? Configuration { get; set; }

    /// <inheritdoc />
    public override string Key => Command;

    /// <inheritdoc />
    public override CharacterStatus MinCharacterStatusRequirement => MinimumStatus;

    /// <inheritdoc />
    public object CreateDefaultConfig() => new DailyRewardConfiguration();

    /// <summary>
    /// Gets the reward of the day.
    /// </summary>
    /// <param name="rewards">The rewards.</param>
    /// <param name="today">The day.</param>
    /// <returns>The reward of the day, or <c>null</c> if there is none.</returns>
    internal static RewardItem? GetRewardOfDay(IList<RewardItem> rewards, DateTime today)
        => rewards.Count == 0 ? null : rewards[(today.Day - 1) % rewards.Count];

    /// <inheritdoc />
    protected override async ValueTask DoHandleCommandAsync(Player player, Arguments arguments)
    {
        if (player.Account is not { } account)
        {
            return;
        }

        var today = DateTime.Now.Date;
        var dayNumber = (float)(today - FirstDay).TotalDays;
        var lastClaim = account.Attributes.FirstOrDefault(a => a.Definition == Stats.DailyRewardLastClaimDay);
        if (lastClaim?.Value >= dayNumber)
        {
            await player.ShowLocalizedBlueMessageAsync(nameof(PlayerMessage.DailyRewardAlreadyClaimed)).ConfigureAwait(false);
            return;
        }

        // Without a way to remember the day, there is no reward.
        if (player.GameContext.Configuration.Attributes.FirstOrDefault(a => a == Stats.DailyRewardLastClaimDay) is not { } definition)
        {
            player.Logger.LogError("The daily reward needs the attribute '{Attribute}' in the configuration.", Stats.DailyRewardLastClaimDay);
            return;
        }

        if (GetRewardOfDay((this.Configuration ??= new DailyRewardConfiguration()).Rewards, today) is not { } reward)
        {
            return;
        }

        if (await player.TryGiveRewardAsync(reward).ConfigureAwait(false) is not { } itemName)
        {
            await player.ShowLocalizedBlueMessageAsync(nameof(PlayerMessage.DailyRewardInventoryFull)).ConfigureAwait(false);
            return;
        }

        if (lastClaim is null)
        {
            lastClaim = player.PersistenceContext.CreateNew<StatAttribute>(definition, 0f);
            account.Attributes.Add(lastClaim);
        }

        lastClaim.Value = dayNumber;
        await player.ShowLocalizedBlueMessageAsync(nameof(PlayerMessage.DailyRewardClaimed), itemName).ConfigureAwait(false);
    }

    /// <summary>
    /// Arguments for this command.
    /// </summary>
    public class Arguments : ArgumentsBase
    {
    }
}
