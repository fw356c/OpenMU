// <copyright file="RemoveNpcChatCommandTest.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Tests;

using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.GameLogic.NPC;
using MUnique.OpenMU.GameLogic.PlugIns.ChatCommands;
using MUnique.OpenMU.Pathfinding;

/// <summary>
/// Tests the <see cref="RemoveNpcChatCommand"/>.
/// </summary>
[TestFixture]
public class RemoveNpcChatCommandTest
{
    /// <summary>
    /// Tests that the removed NPC is not on the map anymore.
    /// </summary>
    [Test]
    public async ValueTask RemovesTheNpcFromTheMapAsync()
    {
        var player = await PlayerTestHelper.CreatePlayerAsync().ConfigureAwait(false);
        player.SelectedCharacter!.CharacterStatus = MUnique.OpenMU.DataModel.Entities.CharacterStatus.GameMaster;
        var map = player.CurrentMap!;
        var position = player.Position;
        var area = new MonsterSpawnArea { GameMap = map.Definition, Quantity = 1, X1 = position.X, X2 = position.X, Y1 = position.Y, Y2 = position.Y };
        var npc = new NonPlayerCharacter(area, new MonsterDefinition { ObjectKind = NpcObjectKind.PassiveNpc }, map);
        npc.Position = position;
        await map.AddAsync(npc).ConfigureAwait(false);
        await player.AddObserverAsync(player).ConfigureAwait(false);
        await ((GameLogic.IBucketMapObserver)player).NewLocateablesInScopeAsync([npc]).ConfigureAwait(false);
        Assert.That(map.GetNpcsInRange(position, 5), Does.Contain(npc));

        await new RemoveNpcChatCommand().HandleCommandAsync(player, $"/removenpc {npc.Id}").ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(npc.IsDisposed, Is.True);
            Assert.That(map.GetNpcsInRange(position, 5), Does.Not.Contain(npc));
        });
    }
}
