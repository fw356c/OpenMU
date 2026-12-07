// <copyright file="StatIncreaseResultPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameServer.RemoteView.Character;

using System.Runtime.InteropServices;
using MUnique.OpenMU.AttributeSystem;
using MUnique.OpenMU.GameLogic;
using MUnique.OpenMU.GameLogic.Attributes;
using MUnique.OpenMU.GameLogic.Views.Character;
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
    /// The number of single responses which are sent at once. The client missed some of thousands of responses
    /// which were sent at once, so they are sent in batches with a pause in between.
    /// </summary>
    private const int ResponsesPerBatch = 25;

    /// <summary>
    /// The pause between the batches of single responses. With 25 responses per 25 ms, the client gets
    /// about 1000 points per second.
    /// </summary>
    private static readonly TimeSpan PauseBetweenBatches = TimeSpan.FromMilliseconds(25);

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

        // The client adds one point for each successful response. So, when multiple points were added
        // (e.g. by the chat command /addstr), one response is sent per point, in batches.
        // This way the client shows the new stats without warping the character.
        var responseCount = Math.Max((int)addedPoints, 1);
        for (var i = 0; i < responseCount; i++)
        {
            if (i > 0 && i % ResponsesPerBatch == 0)
            {
                await Task.Delay(PauseBetweenBatches).ConfigureAwait(false);
            }

            await connection.SendCharacterStatIncreaseResponseAsync(
                addedPoints > 0,
                statType.GetStatType(),
                maximumHealthOrMana,
                attributes[Stats.MaximumShield].ToUInt16Clamped(),
                attributes[Stats.MaximumAbility].ToUInt16Clamped()).ConfigureAwait(false);
        }
    }
}
