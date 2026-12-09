// <copyright file="OfflineStoreChatCommandPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlugIns.ChatCommands;

using System.Runtime.InteropServices;
using MUnique.OpenMU.GameLogic.Attributes;
using MUnique.OpenMU.GameLogic.Offline;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// The chat command which keeps the open personal store of the character in the safe zone after the player leaves:
/// the client closes, the character stays with its store, and the money of the sales goes to the character.
/// The store closes after the configured hours, when it's closed otherwise, or when the account logs in again.
/// </summary>
[Guid("2F6C9A84-3D17-4B5E-9C21-7A4E8D1F6B39")]
[PlugIn]
[Display(Name = nameof(PlugInResources.OfflineStoreChatCommandPlugIn_Name), Description = nameof(PlugInResources.OfflineStoreChatCommandPlugIn_Description), ResourceType = typeof(PlugInResources))]
[ChatCommandHelp(Command, typeof(Arguments), MinimumStatus)]
public class OfflineStoreChatCommandPlugIn : ChatCommandPlugInBase<OfflineStoreChatCommandPlugIn.Arguments>, ISupportCustomConfiguration<OfflineStoreConfiguration>, ISupportDefaultCustomConfiguration, IDisabledByDefault
{
    private const string Command = "/offstore";

    private const CharacterStatus MinimumStatus = CharacterStatus.Normal;

    /// <summary>
    /// Gets or sets the configuration.
    /// </summary>
    public OfflineStoreConfiguration? Configuration { get; set; }

    /// <inheritdoc />
    public override string Key => Command;

    /// <inheritdoc />
    public override CharacterStatus MinCharacterStatusRequirement => MinimumStatus;

    /// <inheritdoc />
    public object CreateDefaultConfig() => new OfflineStoreConfiguration();

    /// <inheritdoc />
    protected override async ValueTask DoHandleCommandAsync(Player player, Arguments arguments)
    {
        if (player.ShopStorage?.StoreOpen is not true)
        {
            await player.ShowLocalizedBlueMessageAsync(nameof(PlayerMessage.OfflineStoreNotOpen)).ConfigureAwait(false);
            return;
        }

        if (!player.IsAtSafezone() || player.CurrentMiniGame is not null)
        {
            await player.ShowLocalizedBlueMessageAsync(nameof(PlayerMessage.OfflineStoreOnlyInSafezone)).ConfigureAwait(false);
            return;
        }

        if (player.Account?.LoginName is not { } loginName)
        {
            return;
        }

        var manager = player.GameContext.OfflinePlayerManager;
        if (manager.IsActive(loginName))
        {
            await player.ShowLocalizedBlueMessageAsync(nameof(PlayerMessage.OfflineLevelingAlreadyActive)).ConfigureAwait(false);
            return;
        }

        var configuration = this.Configuration ??= new OfflineStoreConfiguration();
        var hours = player.Attributes?[Stats.IsVip] > 0 ? configuration.VipHours : configuration.Hours;
        await player.ShowLocalizedBlueMessageAsync(nameof(PlayerMessage.OfflineStoreStarted), hours).ConfigureAwait(false);
        if (!await manager.StartAsync(player, loginName, gameContext => new OfflineStorePlayer(gameContext, loginName, TimeSpan.FromHours(hours)), false).ConfigureAwait(false))
        {
            await player.ShowLocalizedBlueMessageAsync(nameof(PlayerMessage.OfflineLevelingFailed)).ConfigureAwait(false);
        }
    }

    /// <summary>
    /// Arguments for this command.
    /// </summary>
    public class Arguments : ArgumentsBase
    {
    }
}
