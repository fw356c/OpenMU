// <copyright file="SetVipChatCommandPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlugIns.ChatCommands;

using System.Runtime.InteropServices;
using MUnique.OpenMU.GameLogic.Attributes;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// The chat command of game masters which grants the VIP status to the account of a character for a number of days.
/// If the account is VIP already, its VIP status is extended.
/// </summary>
[Guid("8D3F6A21-4C7E-4B95-A0D8-1E6B9C2F5A37")]
[PlugIn]
[Display(Name = nameof(PlugInResources.SetVipChatCommandPlugIn_Name), Description = nameof(PlugInResources.SetVipChatCommandPlugIn_Description), ResourceType = typeof(PlugInResources))]
[ChatCommandHelp(Command, typeof(Arguments), MinimumStatus)]
public class SetVipChatCommandPlugIn : ChatCommandPlugInBase<SetVipChatCommandPlugIn.Arguments>
{
    private const string Command = "/setvip";
    private const CharacterStatus MinimumStatus = CharacterStatus.GameMaster;

    /// <inheritdoc />
    public override string Key => Command;

    /// <inheritdoc />
    public override CharacterStatus MinCharacterStatusRequirement => MinimumStatus;

    /// <summary>
    /// Grants the VIP status to the account of the player for the specified number of days, or extends it.
    /// </summary>
    /// <param name="player">The player.</param>
    /// <param name="days">The number of days.</param>
    /// <returns>The time until the VIP status is valid.</returns>
    public static DateTime GrantVip(Player player, int days)
    {
        var account = player.Account ?? throw new InvalidOperationException("The player has no account.");
        var utcNow = DateTime.UtcNow;
        var grant = account.AttributeGrants.FirstOrDefault(g => g.Attribute?.Id == Stats.IsVip.Id && g.IsValidAt(utcNow) && g.ValidUntil is not null);
        if (grant is null)
        {
            grant = player.PersistenceContext.CreateNew<AccountAttributeGrant>();
            grant.Attribute = player.GameContext.Configuration.Attributes?.FirstOrDefault(a => a.Id == Stats.IsVip.Id) ?? Stats.IsVip;
            grant.Value = 1;
            grant.ValidUntil = utcNow;
            account.AttributeGrants.Add(grant);
        }

        grant.ValidUntil = grant.ValidUntil!.Value.AddDays(days);
        player.RefreshAccountAttributeGrants();
        return grant.ValidUntil.Value;
    }

    /// <inheritdoc />
    protected override async ValueTask DoHandleCommandAsync(Player player, Arguments arguments)
    {
        var targetPlayer = player.GameContext.GetPlayerByCharacterName(arguments.CharacterName ?? string.Empty);
        if (targetPlayer?.SelectedCharacter is null || targetPlayer.Account is null)
        {
            await player.ShowLocalizedBlueMessageAsync(nameof(PlayerMessage.CharacterNotFound), arguments.CharacterName ?? string.Empty).ConfigureAwait(false);
            return;
        }

        if (arguments.Days < 1)
        {
            await player.ShowLocalizedBlueMessageAsync(nameof(PlayerMessage.InvalidVipDays)).ConfigureAwait(false);
            return;
        }

        var validUntil = GrantVip(targetPlayer, arguments.Days);
        await player.ShowLocalizedBlueMessageAsync(nameof(PlayerMessage.VipGranted), targetPlayer.SelectedCharacter.Name, validUntil.ToString("yyyy-MM-dd HH:mm 'UTC'")).ConfigureAwait(false);
        if (targetPlayer != player)
        {
            await targetPlayer.ShowLocalizedBlueMessageAsync(nameof(PlayerMessage.VipStatus), validUntil.ToString("yyyy-MM-dd HH:mm 'UTC'")).ConfigureAwait(false);
        }
    }

    /// <summary>
    /// Arguments for the chat command.
    /// </summary>
    public class Arguments : ArgumentsBase
    {
        /// <summary>
        /// Gets or sets the name of the character.
        /// </summary>
        [ValueReference(ChatCommandValueReference.CharacterName)]
        public string? CharacterName { get; set; }

        /// <summary>
        /// Gets or sets the number of days.
        /// </summary>
        public int Days { get; set; }
    }
}
