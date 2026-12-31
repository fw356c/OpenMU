// <copyright file="SelfDefensePlugInTest.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Tests;

using Moq;
using MUnique.OpenMU.GameLogic;
using MUnique.OpenMU.GameLogic.NPC;
using MUnique.OpenMU.GameLogic.PlugIns;
using MUnique.OpenMU.GameLogic.Views;
using MUnique.OpenMU.Interfaces;
using MUnique.OpenMU.DataModel.Configuration;

/// <summary>
/// Tests for <see cref="SelfDefensePlugIn"/>.
/// </summary>
[TestFixture]
public class SelfDefensePlugInTest
{
    /// <summary>
    /// Ensures that hitting an own summon doesn't start self-defense.
    /// </summary>
    [Test]
    public async ValueTask OwnSummonHitDoesNotStartSelfDefenseAsync()
    {
        var player = await PlayerTestHelper.CreatePlayerAsync().ConfigureAwait(false);

        var summonMock = new Mock<IAttackable>();
        var summonable = summonMock.As<ISummonable>();
        summonable.Setup(s => s.SummonedBy).Returns(player);
        summonable.Setup(s => s.Definition).Returns(new MonsterDefinition());

        var plugIn = new SelfDefensePlugIn();
        plugIn.AttackableGotHit(summonMock.Object, player, new HitInfo(1, 0, DamageAttributes.Undefined));

        Assert.That(player.GameContext.SelfDefenseState, Is.Empty);
    }

    /// <summary>
    /// Ensures that the end of a self-defense is told with both names, and not at all when one of both left the game,
    /// as there is no name to show anymore.
    /// </summary>
    /// <param name="defenderLeft">If set to <c>true</c>, the defender went back to the character selection.</param>
    [TestCase(false)]
    [TestCase(true)]
    public async ValueTask EndIsOnlyToldWhileBothArePlayingAsync(bool defenderLeft)
    {
        var attacker = await PlayerTestHelper.CreatePlayerAsync().ConfigureAwait(false);
        var defender = await PlayerTestHelper.CreatePlayerAsync().ConfigureAwait(false);
        attacker.SelectedCharacter!.Name = "Attacker";
        defender.SelectedCharacter!.Name = "Defender";
        var gameContext = (GameContext)attacker.GameContext;
        gameContext.SelfDefenseState[(attacker, defender)] = DateTime.UtcNow.AddSeconds(-1);
        if (defenderLeft)
        {
            await defender.SetSelectedCharacterAsync(null).ConfigureAwait(false);
        }

        await new SelfDefensePlugIn().ExecuteTaskAsync(gameContext).ConfigureAwait(false);

        Assert.That(gameContext.SelfDefenseState, Is.Empty);
        Mock.Get(attacker.ViewPlugIns.GetPlugIn<IShowMessagePlugIn>()!).Verify(
            p => p.ShowMessageAsync(It.Is<string>(m => m.Contains("Attacker") && m.Contains("Defender")), MessageType.BlueNormal),
            defenderLeft ? Times.Never() : Times.Once());
        Mock.Get(attacker.ViewPlugIns.GetPlugIn<IShowMessagePlugIn>()!).VerifyNoOtherCalls();
    }
}
