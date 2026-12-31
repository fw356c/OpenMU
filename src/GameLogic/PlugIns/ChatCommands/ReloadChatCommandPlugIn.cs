// <copyright file="ReloadChatCommandPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlugIns.ChatCommands;

using System.Runtime.InteropServices;
using MUnique.OpenMU.Persistence;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// The chat command of game masters which reads parts of the configuration again from the database, without a restart:
/// the merchant stores, the drops, the monster spawns or the plugins (e.g. the schedules of the events), or all of them.
/// </summary>
[Guid("6E2B9D47-81C3-4F5A-B0E6-3A9C7D1F2E58")]
[PlugIn]
[Display(Name = nameof(PlugInResources.ReloadChatCommandPlugIn_Name), Description = nameof(PlugInResources.ReloadChatCommandPlugIn_Description), ResourceType = typeof(PlugInResources))]
[ChatCommandHelp(Command, typeof(Arguments), MinimumStatus)]
public class ReloadChatCommandPlugIn : ChatCommandPlugInBase<ReloadChatCommandPlugIn.Arguments>
{
    private const string Command = "/reload";
    private const CharacterStatus MinimumStatus = CharacterStatus.GameMaster;

    /// <inheritdoc />
    public override string Key => Command;

    /// <inheritdoc />
    public override CharacterStatus MinCharacterStatusRequirement => MinimumStatus;

    /// <summary>
    /// Gets the scopes of a word of the command, in Portuguese or English.
    /// </summary>
    /// <param name="word">The word, e.g. "lojas".</param>
    /// <returns>The scopes; empty for an unknown word.</returns>
    public static IReadOnlyList<ConfigurationReloadScope> GetScopes(string? word) => word?.Trim().ToLowerInvariant() switch
    {
        "lojas" or "loja" or "shops" or "shop" => [ConfigurationReloadScope.MerchantStores],
        "drops" or "drop" => [ConfigurationReloadScope.Drops],
        "mobs" or "mob" or "monstros" or "monsters" or "spots" or "spot" or "spawns" => [ConfigurationReloadScope.MonsterSpawns],
        "eventos" or "evento" or "events" or "event" or "plugins" => [ConfigurationReloadScope.PlugIns],
        "tudo" or "all" => [ConfigurationReloadScope.MerchantStores, ConfigurationReloadScope.Drops, ConfigurationReloadScope.MonsterSpawns, ConfigurationReloadScope.PlugIns],
        _ => [],
    };

    /// <inheritdoc />
    protected override async ValueTask DoHandleCommandAsync(Player player, Arguments arguments)
    {
        var scopes = GetScopes(arguments.Scope);
        if (scopes.Count == 0)
        {
            await player.ShowLocalizedBlueMessageAsync(nameof(PlayerMessage.ReloadUsage)).ConfigureAwait(false);
            return;
        }

        if (player.GameContext.PersistenceContextProvider is not IConfigurationReloader reloader)
        {
            await player.ShowLocalizedBlueMessageAsync(nameof(PlayerMessage.ReloadNotSupported)).ConfigureAwait(false);
            return;
        }

        foreach (var scope in scopes)
        {
            var count = await reloader.ReloadAsync(scope).ConfigureAwait(false);
            player.Logger.LogInformation("{Name} reloaded {Scope}: {Count}", player.Name, scope, count);
            var messageKey = scope switch
            {
                ConfigurationReloadScope.MerchantStores => nameof(PlayerMessage.ReloadedMerchantStores),
                ConfigurationReloadScope.Drops => nameof(PlayerMessage.ReloadedDrops),
                ConfigurationReloadScope.MonsterSpawns => nameof(PlayerMessage.ReloadedMonsterSpawns),
                _ => nameof(PlayerMessage.ReloadedPlugIns),
            };
            await player.ShowLocalizedBlueMessageAsync(messageKey, count).ConfigureAwait(false);
        }
    }

    /// <summary>
    /// Arguments for the chat command.
    /// </summary>
    public class Arguments : ArgumentsBase
    {
        /// <summary>
        /// Gets or sets what is reloaded: lojas, drops, mobs, eventos or tudo.
        /// </summary>
        public string? Scope { get; set; }
    }
}
