// <copyright file="UpdateCharacterStatsPlugInSeason2.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameServer.RemoteView.Character;

using System.Runtime.InteropServices;
using MUnique.OpenMU.GameLogic;
using MUnique.OpenMU.GameLogic.Attributes;
using MUnique.OpenMU.GameLogic.Views.Character;
using MUnique.OpenMU.Network.Packets.ServerToClient;
using MUnique.OpenMU.Network.PlugIns;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// The implementation of the <see cref="IUpdateCharacterStatsPlugIn"/> for season 2 clients, which sends the <see cref="CharacterInformationSeason2"/>.
/// </summary>
[PlugIn]
[Display(Name = nameof(PlugInResources.UpdateCharacterStatsPlugInSeason2_Name), Description = nameof(PlugInResources.UpdateCharacterStatsPlugInSeason2_Description), ResourceType = typeof(PlugInResources))]
[Guid("2F6A9C4E-7B1D-4E83-A5C2-9D0E6B8F1A37")]
[MinimumClient(2, 0, ClientLanguage.Invariant)]
public class UpdateCharacterStatsPlugInSeason2 : IUpdateCharacterStatsPlugIn
{
    private readonly RemotePlayer _player;

    /// <summary>
    /// Initializes a new instance of the <see cref="UpdateCharacterStatsPlugInSeason2"/> class.
    /// </summary>
    /// <param name="player">The player.</param>
    public UpdateCharacterStatsPlugInSeason2(RemotePlayer player) => this._player = player;

    /// <inheritdoc/>
    public async ValueTask UpdateCharacterStatsAsync()
    {
        var connection = this._player.Connection;
        if (connection is null || this._player.Account is null)
        {
            return;
        }

        await connection.SendCharacterInformationSeason2Async(
            this._player.Position.X,
            this._player.Position.Y,
            (byte)this._player.SelectedCharacter!.CurrentMap!.Number.ToUnsigned(),
            (uint)this._player.SelectedCharacter.Experience,
            (uint)this._player.GameServerContext.ExperienceTable[(int)this._player.Attributes![Stats.Level] + 1],
            (ushort)Math.Max(0, this._player.SelectedCharacter.LevelUpPoints),
            (ushort)this._player.Attributes[Stats.BaseStrength],
            (ushort)this._player.Attributes[Stats.BaseAgility],
            (ushort)this._player.Attributes[Stats.BaseVitality],
            (ushort)this._player.Attributes[Stats.BaseEnergy],
            this._player.Attributes[Stats.CurrentHealth].ToUInt16Clamped(),
            this._player.Attributes[Stats.MaximumHealth].ToUInt16Clamped(),
            this._player.Attributes[Stats.CurrentMana].ToUInt16Clamped(),
            this._player.Attributes[Stats.MaximumMana].ToUInt16Clamped(),
            this._player.Attributes[Stats.CurrentShield].ToUInt16Clamped(),
            this._player.Attributes[Stats.MaximumShield].ToUInt16Clamped(),
            this._player.Attributes[Stats.CurrentAbility].ToUInt16Clamped(),
            this._player.Attributes[Stats.MaximumAbility].ToUInt16Clamped(),
            (uint)this._player.Money,
            this._player.SelectedCharacter.State.Convert(),
            this._player.SelectedCharacter.CharacterStatus.Convert(),
            (ushort)this._player.SelectedCharacter.UsedFruitPoints,
            this._player.SelectedCharacter.GetMaximumFruitPoints(),
            (ushort)this._player.Attributes[Stats.BaseLeadership],
            (ushort)this._player.SelectedCharacter.UsedNegFruitPoints,
            this._player.SelectedCharacter.GetMaximumFruitPoints(),
            direction: this._player.Rotation.ToPacketByte())
            .ConfigureAwait(false);

        await this._player.InvokeViewPlugInAsync<IApplyKeyConfigurationPlugIn>(p => p.ApplyKeyConfigurationAsync()).ConfigureAwait(false);
    }
}
