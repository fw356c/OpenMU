// <copyright file="StatIncreaseResultPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameServer.RemoteView.Character;

using System.Runtime.InteropServices;
using MUnique.OpenMU.AttributeSystem;
using MUnique.OpenMU.GameLogic;
using MUnique.OpenMU.GameLogic.Attributes;
using MUnique.OpenMU.GameLogic.Views.Character;
using MUnique.OpenMU.GameLogic.Views.Inventory;
using MUnique.OpenMU.GameLogic.Views.World;
using MUnique.OpenMU.Network.Packets.ServerToClient;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// The default implementation of the <see cref="IStatIncreaseResultPlugIn"/> which is forwarding everything to the game client with specific data packets.
/// </summary>
[PlugIn]
[Display(Name = nameof(PlugInResources.StatIncreaseResultPlugIn_Name), Description = nameof(PlugInResources.StatIncreaseResultPlugIn_Description), ResourceType = typeof(PlugInResources))]
[Guid("ce603b3c-cf25-426f-9cb9-5cc367843de8")]
public class StatIncreaseResultPlugIn : IStatIncreaseResultPlugIn
{
    /// <summary>
    /// The maximum number of points which are sent as single responses. The client misses some of them when
    /// it gets thousands at once, so for more points the complete character information is sent instead.
    /// </summary>
    private const int MaximumSingleResponses = 100;

    private readonly RemotePlayer _player;

    /// <summary>
    /// Initializes a new instance of the <see cref="StatIncreaseResultPlugIn"/> class.
    /// </summary>
    /// <param name="player">The player.</param>
    public StatIncreaseResultPlugIn(RemotePlayer player) => this._player = player;

    /// <inheritdoc/>
    public async ValueTask StatIncreaseResultAsync(AttributeDefinition statType, ushort addedPoints)
    {
        var connection = this._player.Connection;
        if (connection is null)
        {
            return;
        }

        var attributes = this._player.Attributes!;
        ushort maximumHealthOrMana = 0;
        if (statType == Stats.BaseEnergy)
        {
            maximumHealthOrMana = attributes[Stats.MaximumMana].ToUInt16Clamped();
        }
        else if (statType == Stats.BaseVitality)
        {
            maximumHealthOrMana = attributes[Stats.MaximumHealth].ToUInt16Clamped();
        }
        else
        {
            // Other stats don't change the maximum health or mana, so it stays 0.
        }

        if (addedPoints > MaximumSingleResponses)
        {
            await this.ResendCharacterAsync().ConfigureAwait(false);
            return;
        }

        // The client adds one point for each successful response. So, when a few points were added
        // (e.g. by the chat command /addstr), one response is sent per point. This way the client shows
        // the new stats right away, without warping the character.
        var responseCount = Math.Max((int)addedPoints, 1);
        for (var i = 0; i < responseCount; i++)
        {
            await connection.SendCharacterStatIncreaseResponseAsync(
                addedPoints > 0,
                statType.GetStatType(),
                maximumHealthOrMana,
                attributes[Stats.MaximumShield].ToUInt16Clamped(),
                attributes[Stats.MaximumAbility].ToUInt16Clamped()).ConfigureAwait(false);
        }
    }

    /// <summary>
    /// Sends the complete character information with the exact stats and level up points.
    /// The client creates its character again with it, so the old one is removed from its view before,
    /// and the character is warped in place afterwards to show it again.
    /// </summary>
    private async ValueTask ResendCharacterAsync()
    {
        var player = this._player;
        var map = player.CurrentMap!;

        await player.InvokeViewPlugInAsync<IObjectsOutOfScopePlugIn>(p => p.ObjectsOutOfScopeAsync(player.GetAsEnumerable())).ConfigureAwait(false);
        await player.InvokeViewPlugInAsync<IUpdateCharacterStatsPlugIn>(p => p.UpdateCharacterStatsAsync()).ConfigureAwait(false);
        await player.InvokeViewPlugInAsync<IUpdateInventoryListPlugIn>(p => p.UpdateInventoryListAsync()).ConfigureAwait(false);
        var currentGate = new Persistence.BasicModel.ExitGate
        {
            Map = map.Definition,
            X1 = player.Position.X,
            X2 = player.Position.X,
            Y1 = player.Position.Y,
            Y2 = player.Position.Y,
        };

        await player.WarpToAsync(currentGate).ConfigureAwait(false);
    }
}