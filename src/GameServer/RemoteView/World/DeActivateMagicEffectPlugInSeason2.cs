// <copyright file="DeActivateMagicEffectPlugInSeason2.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameServer.RemoteView.World;

using System.Runtime.InteropServices;
using MUnique.OpenMU.GameLogic;
using MUnique.OpenMU.GameLogic.Views;
using MUnique.OpenMU.GameLogic.Views.World;
using MUnique.OpenMU.Network.Packets.ServerToClient;
using MUnique.OpenMU.Network.PlugIns;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// The implementation of the <see cref="IActivateMagicEffectPlugIn"/> and <see cref="IDeactivateMagicEffectPlugIn"/>
/// for season 2 clients.
/// </summary>
/// <remarks>
/// The 1.02c client doesn't show the effect of the elf soldier buff. Because this buff raises the damage and
/// defense, it's shown like the damage and defense buffs of the elf. All other effects are sent like for older clients.
/// </remarks>
[PlugIn]
[Display(Name = nameof(PlugInResources.DeActivateMagicEffectPlugInSeason2_Name), Description = nameof(PlugInResources.DeActivateMagicEffectPlugInSeason2_Description), ResourceType = typeof(PlugInResources))]
[Guid("C1F5A8D3-7E2B-4D49-A6C0-8B3E1F9D2A74")]
[MinimumClient(2, 0, ClientLanguage.Invariant)]
public class DeActivateMagicEffectPlugInSeason2 : IActivateMagicEffectPlugIn, IDeactivateMagicEffectPlugIn
{
    /// <summary>
    /// The number of the magic effect of the elf soldier buff, as defined by the data initialization of season 6.
    /// </summary>
    private const short ElfSoldierBuff = 3;

    private readonly RemotePlayer _player;
    private readonly DeActivateMagicEffectPlugIn _defaultPlugIn;

    /// <summary>
    /// Initializes a new instance of the <see cref="DeActivateMagicEffectPlugInSeason2"/> class.
    /// </summary>
    /// <param name="player">The player.</param>
    public DeActivateMagicEffectPlugInSeason2(RemotePlayer player)
    {
        this._player = player;
        this._defaultPlugIn = new DeActivateMagicEffectPlugIn(player);
    }

    /// <inheritdoc/>
    public ValueTask ActivateMagicEffectAsync(MagicEffect effect, IAttackable affectedObject)
    {
        return effect.Definition.Number == ElfSoldierBuff
            ? this.SendElfBuffEffectsAsync(affectedObject, true)
            : this._defaultPlugIn.ActivateMagicEffectAsync(effect, affectedObject);
    }

    /// <inheritdoc/>
    public ValueTask DeactivateMagicEffectAsync(MagicEffect effect, IAttackable affectedObject)
    {
        return effect.Definition.Number == ElfSoldierBuff
            ? this.SendElfBuffEffectsAsync(affectedObject, false)
            : this._defaultPlugIn.DeactivateMagicEffectAsync(effect, affectedObject);
    }

    private async ValueTask SendElfBuffEffectsAsync(IAttackable affectedObject, bool isActive)
    {
        if (this._player.Connection is not { Connected: true } connection)
        {
            return;
        }

        var objectId = affectedObject.GetId(this._player);
        await connection.SendMagicEffectStatusAsync(isActive, objectId, (byte)EffectNumbers.DamageBuff).ConfigureAwait(false);
        await connection.SendMagicEffectStatusAsync(isActive, objectId, (byte)EffectNumbers.DefenseBuff).ConfigureAwait(false);
    }
}
