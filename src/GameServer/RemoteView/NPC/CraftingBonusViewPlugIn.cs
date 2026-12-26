// <copyright file="CraftingBonusViewPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameServer.RemoteView.NPC;

using System.Runtime.InteropServices;
using MUnique.OpenMU.GameLogic.Views.NPC;
using MUnique.OpenMU.Network.Packets.ServerToClient;
using MUnique.OpenMU.Network.PlugIns;
using MUnique.OpenMU.PlugIns;
using CraftingBonusInformation = MUnique.OpenMU.GameLogic.Views.NPC.CraftingBonusInformation;

/// <summary>
/// The implementation of the <see cref="ICraftingBonusViewPlugIn"/> for the open source client, which shows the
/// crafting bonuses next to the success rate of the chaos machine.
/// </summary>
[PlugIn]
[Display(Name = nameof(PlugInResources.CraftingBonusViewPlugIn_Name), Description = nameof(PlugInResources.CraftingBonusViewPlugIn_Description), ResourceType = typeof(PlugInResources))]
[Guid("8D2F6B41-3C95-4E7A-B1D8-5A0C9E3F7246")]
[MinimumClient(106, 3, ClientLanguage.Invariant)]
public class CraftingBonusViewPlugIn : ICraftingBonusViewPlugIn
{
    private readonly RemotePlayer _player;

    /// <summary>
    /// Initializes a new instance of the <see cref="CraftingBonusViewPlugIn"/> class.
    /// </summary>
    /// <param name="player">The player.</param>
    public CraftingBonusViewPlugIn(RemotePlayer player) => this._player = player;

    /// <inheritdoc />
    public async ValueTask ShowCraftingBonusAsync(CraftingBonusInformation bonus)
    {
        await this._player.Connection.SendCraftingBonusInformationAsync(
            ToSignedField(bonus.CastleBonus),
            ToSignedField(bonus.CrywolfBonus),
            ToSignedField(bonus.TotalBonus)).ConfigureAwait(false);
    }

    /// <summary>
    /// Converts the value to the field of the packet, which holds a signed 16-bit integer.
    /// </summary>
    private static ushort ToSignedField(int value) => (ushort)(short)Math.Clamp(value, short.MinValue, short.MaxValue);
}
