// <copyright file="ShowCharacterListPlugInSeason2.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameServer.RemoteView.Character;

using System.Runtime.InteropServices;
using MUnique.OpenMU.DataModel.Entities;
using MUnique.OpenMU.GameLogic.Attributes;
using MUnique.OpenMU.GameLogic.Views.Character;
using MUnique.OpenMU.GameServer.RemoteView.Guild;
using MUnique.OpenMU.Interfaces;
using MUnique.OpenMU.Network;
using MUnique.OpenMU.Network.Packets.ServerToClient;
using MUnique.OpenMU.Network.PlugIns;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// The implementation of the <see cref="IShowCharacterListPlugIn"/> for season 2 clients, which sends the <see cref="CharacterListSeason2"/>.
/// </summary>
[PlugIn]
[Display(Name = nameof(PlugInResources.ShowCharacterListPlugInSeason2_Name), Description = nameof(PlugInResources.ShowCharacterListPlugInSeason2_Description), ResourceType = typeof(PlugInResources))]
[Guid("7E3B5A91-2C4D-4F68-9A1E-6D8C0B2F5E43")]
[MinimumClient(2, 0, ClientLanguage.Invariant)]
public class ShowCharacterListPlugInSeason2 : IShowCharacterListPlugIn
{
    private readonly RemotePlayer _player;

    /// <summary>
    /// Initializes a new instance of the <see cref="ShowCharacterListPlugInSeason2"/> class.
    /// </summary>
    /// <param name="player">The player.</param>
    public ShowCharacterListPlugInSeason2(RemotePlayer player) => this._player = player;

    /// <inheritdoc/>
    public async ValueTask ShowCharacterListAsync()
    {
        var connection = this._player.Connection;
        if (connection is null || this._player.Account is not { } account)
        {
            return;
        }

        await this.SendCharacterListAsync(connection, account, CreateUnlockFlags(account)).ConfigureAwait(false);
    }

    private static CharacterCreationUnlockFlags CreateUnlockFlags(Account account)
    {
        byte aggregatedFlags = 0;
        var result = account.UnlockedCharacterClasses?
            .Where(c => c.IsActive)
            .Select(c => c.CreationAllowedFlag)
            .Aggregate(aggregatedFlags, (current, flag) => (byte)(current | flag)) ?? 0;
        return (CharacterCreationUnlockFlags)result;
    }

    private async ValueTask SendCharacterListAsync(IConnection connection, Account account, CharacterCreationUnlockFlags unlockFlags)
    {
        // The positions are written by index, so both loops go through the same list in slot order.
        var characters = account.Characters.OrderBy(c => c.CharacterSlot).ToList();
        var guildPositions = new GuildPosition?[characters.Count];
        int i = 0;
        foreach (var character in characters)
        {
            guildPositions[i] = await this._player.GameServerContext.GuildServer.GetGuildPositionAsync(character.Id).ConfigureAwait(false);
            i++;
        }

        var appearanceSerializer = this._player.AppearanceSerializer;
        int Write()
        {
            var size = CharacterListSeason2Ref.GetRequiredSize(characters.Count);
            var span = connection.Output.GetSpan(size)[..size];
            var packet = new CharacterListSeason2Ref(span)
            {
                UnlockFlags = unlockFlags,
                CharacterCount = (byte)characters.Count,
            };

            var j = 0;
            foreach (var character in characters)
            {
                var characterData = packet[j];
                characterData.SlotIndex = character.CharacterSlot;
                characterData.Name = character.Name;
                characterData.Level = (ushort)(character.Attributes.FirstOrDefault(s => s.Definition == Stats.Level)?.Value ?? 1);
                characterData.Status = character.CharacterStatus.Convert();
                characterData.GuildPosition = guildPositions[j].Convert();
                appearanceSerializer.WriteAppearanceData(characterData.Appearance, new CharacterAppearanceDataAdapter(character), false);
                j++;
            }

            return size;
        }

        await connection.SendAsync(Write).ConfigureAwait(false);
    }
}
