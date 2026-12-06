// <copyright file="VipChatCommandPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlugIns.ChatCommands;

using System.Runtime.InteropServices;
using MUnique.OpenMU.GameLogic.Attributes;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// The chat command which shows the player until when the VIP status of the account is valid.
/// </summary>
[Guid("2A7C4E91-6B3D-4F58-9E1A-7D5B3C8F0E26")]
[PlugIn]
[Display(Name = nameof(PlugInResources.VipChatCommandPlugIn_Name), Description = nameof(PlugInResources.VipChatCommandPlugIn_Description), ResourceType = typeof(PlugInResources))]
[ChatCommandHelp(Command, CharacterStatus.Normal)]
public class VipChatCommandPlugIn : IChatCommandPlugIn
{
    private const string Command = "/vip";

    /// <inheritdoc />
    public string Key => Command;

    /// <inheritdoc />
    public CharacterStatus MinCharacterStatusRequirement => CharacterStatus.Normal;

    /// <inheritdoc />
    public async ValueTask HandleCommandAsync(Player player, string command)
    {
        var utcNow = DateTime.UtcNow;
        var validUntil = player.Account?.AttributeGrants
            .Where(g => g.Attribute?.Id == Stats.IsVip.Id && g.IsValidAt(utcNow))
            .Select(g => g.ValidUntil ?? DateTime.MaxValue)
            .DefaultIfEmpty(DateTime.MinValue)
            .Max() ?? DateTime.MinValue;
        if (validUntil == DateTime.MinValue)
        {
            await player.ShowLocalizedBlueMessageAsync(nameof(PlayerMessage.NotVip)).ConfigureAwait(false);
            return;
        }

        await player.ShowLocalizedBlueMessageAsync(nameof(PlayerMessage.VipStatus), validUntil.ToString("yyyy-MM-dd HH:mm 'UTC'")).ConfigureAwait(false);
    }
}
