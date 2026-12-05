// <copyright file="NewNpcsInScopePlugInSeason2.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameServer.RemoteView.World;

using System.Runtime.InteropServices;
using MUnique.OpenMU.GameLogic;
using MUnique.OpenMU.GameLogic.NPC;
using MUnique.OpenMU.GameLogic.Views.World;
using MUnique.OpenMU.Network;
using MUnique.OpenMU.Network.Packets.ServerToClient;
using MUnique.OpenMU.Network.PlugIns;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// The implementation of the <see cref="INewNpcsInScopePlugIn"/> for season 2 clients, which sends the <see cref="AddNpcsToScopeSeason2"/>.
/// </summary>
[PlugIn]
[Display(Name = nameof(PlugInResources.NewNpcsInScopePlugInSeason2_Name), Description = nameof(PlugInResources.NewNpcsInScopePlugInSeason2_Description), ResourceType = typeof(PlugInResources))]
[Guid("5D2E8B47-1A6C-4F39-B0D4-7C3E9A1F6B25")]
[MinimumClient(2, 0, ClientLanguage.Invariant)]
public class NewNpcsInScopePlugInSeason2 : INewNpcsInScopePlugIn
{
    private readonly RemotePlayer _player;

    /// <summary>
    /// Initializes a new instance of the <see cref="NewNpcsInScopePlugInSeason2"/> class.
    /// </summary>
    /// <param name="player">The player.</param>
    public NewNpcsInScopePlugInSeason2(RemotePlayer player) => this._player = player;

    /// <inheritdoc/>
    public async ValueTask NewNpcsInScopeAsync(IEnumerable<NonPlayerCharacter> newObjects, bool isSpawned = true)
    {
        var connection = this._player.Connection;
        if (connection is null || newObjects is null || !newObjects.Any())
        {
            return;
        }

        var summons = newObjects.OfType<Monster>().Where(m => m.SummonedBy is { }).ToList();
        var npcs = newObjects.Except(summons).ToList();
        if (npcs.Any())
        {
            await NpcsInScopeAsync(isSpawned, connection, npcs).ConfigureAwait(false);
        }

        if (summons.Any())
        {
            await SummonedMonstersInScopeAsync(isSpawned, connection, summons).ConfigureAwait(false);
        }
    }

    private static async ValueTask NpcsInScopeAsync(bool isSpawned, IConnection connection, ICollection<NonPlayerCharacter> npcs)
    {
        int Write()
        {
            var size = AddNpcsToScopeSeason2Ref.GetRequiredSize(npcs.Count);
            var span = connection.Output.GetSpan(size)[..size];
            var packet = new AddNpcsToScopeSeason2Ref(span)
            {
                NpcCount = (byte)npcs.Count,
            };

            int i = 0;
            foreach (var npc in npcs)
            {
                var npcBlock = packet[i];
                npcBlock.Id = npc.Id;
                if (isSpawned)
                {
                    npcBlock.Id |= 0x8000;
                }

                npcBlock.TypeNumber = (ushort)npc.Definition.Number;
                npcBlock.CurrentPositionX = npc.Position.X;
                npcBlock.CurrentPositionY = npc.Position.Y;
                if (npc is Monster monster)
                {
                    npcBlock.IsPoisoned = monster.MagicEffectList.ContainsEffect(EffectNumbers.Poisoned);
                    npcBlock.IsIced = monster.MagicEffectList.ContainsEffect(EffectNumbers.Iced);
                    npcBlock.IsDamageBuffed = monster.MagicEffectList.ContainsEffect(EffectNumbers.DamageBuff);
                    npcBlock.IsDefenseBuffed = monster.MagicEffectList.ContainsEffect(EffectNumbers.DefenseBuff);
                }

                var supportWalk = npc as ISupportWalk;
                if (supportWalk?.IsWalking ?? false)
                {
                    npcBlock.TargetPositionX = supportWalk.WalkTarget.X;
                    npcBlock.TargetPositionY = supportWalk.WalkTarget.Y;
                }
                else
                {
                    npcBlock.TargetPositionX = npc.Position.X;
                    npcBlock.TargetPositionY = npc.Position.Y;
                }

                npcBlock.Rotation = npc.Rotation.ToPacketByte();
                i++;
            }

            return size;
        }

        await connection.SendAsync(Write).ConfigureAwait(false);
    }

    private static async ValueTask SummonedMonstersInScopeAsync(bool isSpawned, IConnection connection, ICollection<Monster> summons)
    {
        int Write()
        {
            var size = AddSummonedMonstersToScope095Ref.GetRequiredSize(summons.Count);
            var span = connection.Output.GetSpan(size)[..size];
            var packet = new AddSummonedMonstersToScope095Ref(span)
            {
                MonsterCount = (byte)summons.Count,
            };

            int i = 0;
            foreach (var summon in summons)
            {
                var block = packet[i];
                block.Id = summon.Id;
                if (isSpawned)
                {
                    block.Id |= 0x8000;
                }

                block.TypeNumber = (byte)summon.Definition.Number;
                block.CurrentPositionX = summon.Position.X;
                block.CurrentPositionY = summon.Position.Y;
                block.IsPoisoned = summon.MagicEffectList.ContainsEffect(EffectNumbers.Poisoned);
                block.IsIced = summon.MagicEffectList.ContainsEffect(EffectNumbers.Iced);
                block.IsDamageBuffed = summon.MagicEffectList.ContainsEffect(EffectNumbers.DamageBuff);
                block.IsDefenseBuffed = summon.MagicEffectList.ContainsEffect(EffectNumbers.DefenseBuff);

                var supportWalk = summon as ISupportWalk;
                if (supportWalk?.IsWalking ?? false)
                {
                    block.TargetPositionX = supportWalk.WalkTarget.X;
                    block.TargetPositionY = supportWalk.WalkTarget.Y;
                }
                else
                {
                    block.TargetPositionX = summon.Position.X;
                    block.TargetPositionY = summon.Position.Y;
                }

                block.Rotation = summon.Rotation.ToPacketByte();
                block.OwnerCharacterName = summon.SummonedBy?.Name ?? string.Empty;
                i++;
            }

            return size;
        }

        await connection.SendAsync(Write).ConfigureAwait(false);
    }
}