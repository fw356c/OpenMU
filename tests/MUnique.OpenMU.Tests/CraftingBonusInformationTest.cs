// <copyright file="CraftingBonusInformationTest.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Tests;

using Moq;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.DataModel.Configuration.ItemCrafting;
using MUnique.OpenMU.DataModel.Entities;
using MUnique.OpenMU.GameLogic;
using MUnique.OpenMU.GameLogic.CastleSiege;
using MUnique.OpenMU.GameLogic.Crywolf;
using MUnique.OpenMU.GameLogic.NPC;
using MUnique.OpenMU.GameLogic.PlayerActions;
using MUnique.OpenMU.GameLogic.PlayerActions.Items;
using MUnique.OpenMU.GameLogic.Views.NPC;
using MUnique.OpenMU.GameServer.RemoteView.NPC;

/// <summary>
/// Tests that the crafting bonuses of the castle owner and of the crywolf fortress are sent to the client,
/// which shows them next to the success rate it calculates.
/// </summary>
[TestFixture]
public class CraftingBonusInformationTest
{
    private static readonly CastleSiegeOwnerBenefitConfiguration CastleConfiguration = new() { CraftingBonusPercentage = 5 };

    /// <summary>
    /// Tests that both bonuses and their total are sent when the chaos machine is opened.
    /// </summary>
    [Test]
    public async ValueTask BonusesAreSentWhenTheChaosMachineIsOpenedAsync()
    {
        var (player, gameContext) = await CreatePlayerAsync().ConfigureAwait(false);
        var castle = GetCastlePlugIn(gameContext);
        castle.ApplyBenefits(player, CastleConfiguration, hasBenefits: true);
        await CreateCrywolfPlugInAsync(gameContext, player, chaosRatePenalty: 10).ConfigureAwait(false);
        var view = Mock.Get(player.ViewPlugIns.GetPlugIn<ICraftingBonusViewPlugIn>()!);
        view.Invocations.Clear();

        await new TalkNpcAction().TalkToNpcAsync(player, CreateChaosMachine()).ConfigureAwait(false);

        view.Verify(v => v.ShowCraftingBonusAsync(new CraftingBonusInformation(5, -10, -5)), Times.Once);
    }

    /// <summary>
    /// Tests that a change of the crywolf bonus is sent, and that its penalty is negative.
    /// </summary>
    [Test]
    public async ValueTask CrywolfPenaltyIsSentWhenItStartsAsync()
    {
        var (player, gameContext) = await CreatePlayerAsync().ConfigureAwait(false);
        var view = Mock.Get(player.ViewPlugIns.GetPlugIn<ICraftingBonusViewPlugIn>()!);

        await CreateCrywolfPlugInAsync(gameContext, player, chaosRatePenalty: 10).ConfigureAwait(false);

        view.Verify(v => v.ShowCraftingBonusAsync(new CraftingBonusInformation(0, -10, -10)), Times.Once);
    }

    /// <summary>
    /// Tests that the removal of the bonus of the castle owner is sent.
    /// </summary>
    [Test]
    public async ValueTask RemovedCastleBonusIsSentAsync()
    {
        var (player, gameContext) = await CreatePlayerAsync().ConfigureAwait(false);
        var castle = GetCastlePlugIn(gameContext);
        castle.ApplyBenefits(player, CastleConfiguration, hasBenefits: true);
        Assert.That(player.GetCraftingBonus(), Is.EqualTo(new CraftingBonusInformation(5, 0, 5)));
        var view = Mock.Get(player.ViewPlugIns.GetPlugIn<ICraftingBonusViewPlugIn>()!);

        // Without a castle siege, the player doesn't belong to the castle owner.
        await castle.UpdatePlayerAsync(player, CastleConfiguration).ConfigureAwait(false);

        view.Verify(v => v.ShowCraftingBonusAsync(new CraftingBonusInformation(0, 0, 0)), Times.Once);
    }

    /// <summary>
    /// Tests that an unchanged bonus isn't sent again.
    /// </summary>
    [Test]
    public async ValueTask UnchangedCastleBonusIsNotSentAsync()
    {
        var (player, gameContext) = await CreatePlayerAsync().ConfigureAwait(false);
        var castle = GetCastlePlugIn(gameContext);
        var view = Mock.Get(player.ViewPlugIns.GetPlugIn<ICraftingBonusViewPlugIn>()!);

        await castle.UpdatePlayerAsync(player, CastleConfiguration).ConfigureAwait(false);

        view.Verify(v => v.ShowCraftingBonusAsync(It.IsAny<CraftingBonusInformation>()), Times.Never);
    }

    /// <summary>
    /// Tests the packet, which the open source client parses at fixed offsets, with negative values.
    /// </summary>
    [Test]
    public async ValueTask PacketHasTheOffsetsOfTheClientAsync()
    {
        var (player, output) = PlayerTestHelper.CreateRemotePlayer();

        await new CraftingBonusViewPlugIn(player).ShowCraftingBonusAsync(new CraftingBonusInformation(5, -10, -5)).ConfigureAwait(false);

        Assert.That(output.ToArray(), Is.EqualTo(new byte[] { 0xC1, 10, 0xF4, 0x20, 5, 0, 0xF6, 0xFF, 0xFB, 0xFF }));
    }

    private static async ValueTask<(Player Player, GameContext GameContext)> CreatePlayerAsync()
    {
        var gameContext = (GameContext)GameContextTestHelper.CreateGameContext();
        var player = await PlayerTestHelper.CreatePlayerAsync(gameContext).ConfigureAwait(false);
        await player.PlayerState.TryAdvanceToAsync(PlayerState.EnteredWorld).ConfigureAwait(false);
        await gameContext.AddPlayerAsync(player).ConfigureAwait(false);
        return (player, gameContext);
    }

    private static CastleSiegeOwnerBenefitPlugIn GetCastlePlugIn(GameContext gameContext)
    {
        // It's the instance which the plugin manager created, like on a running server.
        var plugIn = gameContext.FeaturePlugIns.GetPlugIn<CastleSiegeOwnerBenefitPlugIn>()!;
        plugIn.Configuration = CastleConfiguration;
        return plugIn;
    }

    private static async ValueTask CreateCrywolfPlugInAsync(GameContext gameContext, Player player, byte chaosRatePenalty)
    {
        using (var persistenceContext = gameContext.PersistenceContextProvider.CreateNewTypedContext(typeof(CrywolfData), false, gameContext.Configuration))
        {
            var data = persistenceContext.CreateNew<CrywolfData>();
            data.IsOccupied = true;
            data.LastBattleEnd = DateTime.UtcNow;
            await persistenceContext.SaveChangesAsync().ConfigureAwait(false);
        }

        // The map of the event doesn't exist in the test configuration. The occupation state applies anyway.
        var plugIn = gameContext.FeaturePlugIns.GetPlugIn<CrywolfPlugIn>()!;
        plugIn.Configuration = new CrywolfEventDefinition { MapNumber = 999, IsPenaltyActive = true, ChaosRatePenalty = chaosRatePenalty };
        await plugIn.PlayerStateChangedAsync(player, PlayerState.CharacterSelection, PlayerState.EnteredWorld).ConfigureAwait(false);
        await plugIn.ExecuteTaskAsync(gameContext).ConfigureAwait(false);
    }

    private static NonPlayerCharacter CreateChaosMachine()
    {
        var definition = new Mock<MonsterDefinition>();
        definition.SetupAllProperties();
        definition.Setup(d => d.ItemCraftings).Returns(new List<ItemCrafting> { new() });
        definition.Object.NpcWindow = NpcWindow.ChaosMachine;
        return new NonPlayerCharacter(null!, definition.Object, null!);
    }
}
