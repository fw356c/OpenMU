// <copyright file="CastleSiegeOwnerCraftingBonusTest.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Tests;

using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.DataModel.Configuration.ItemCrafting;
using MUnique.OpenMU.DataModel.Entities;
using MUnique.OpenMU.GameLogic;
using MUnique.OpenMU.GameLogic.Attributes;
using MUnique.OpenMU.GameLogic.CastleSiege;
using MUnique.OpenMU.GameLogic.NPC;
using MUnique.OpenMU.GameLogic.PlayerActions;
using MUnique.OpenMU.GameLogic.PlayerActions.Items;
using MUnique.OpenMU.GameLogic.PlugIns;
using MUnique.OpenMU.GameLogic.Views.NPC;
using MUnique.OpenMU.GameServer;
using MUnique.OpenMU.GameServer.RemoteView.NPC;
using MUnique.OpenMU.Network.PlugIns;
using MUnique.OpenMU.Interfaces;
using MUnique.OpenMU.Persistence.InMemory;
using MUnique.OpenMU.PlugIns;
using BasicModel = MUnique.OpenMU.Persistence.BasicModel;

/// <summary>
/// Tests the crafting bonus of the castle owner like on a running server: the plugins are discovered and configured
/// by the plugin manager, the castle is occupied by a guild without an alliance, and its guild master is online.
/// </summary>
[TestFixture]
public class CastleSiegeOwnerCraftingBonusTest
{
    private const uint OwnerGuildId = 10;

    private static readonly Guid BenefitPlugInId = typeof(CastleSiegeOwnerBenefitPlugIn).GUID;

    /// <summary>
    /// Tests that the guild master of the castle owner gets the crafting bonus, which is added to the success rate
    /// of its craftings, and that it's sent to the client when the chaos machine is opened.
    /// </summary>
    [Test]
    public async ValueTask GuildMasterOfTheOwnerGetsTheCraftingBonusAsync()
    {
        var (gameContext, owner) = await CreateServerAsync(new CastleSiegeOwnerBenefitConfiguration { CraftingBonusPercentage = 40 }, isActive: true).ConfigureAwait(false);

        await RunPeriodicTasksAsync(gameContext).ConfigureAwait(false);
        var view = Mock.Get(owner.ViewPlugIns.GetPlugIn<ICraftingBonusViewPlugIn>()!);
        view.Invocations.Clear();
        await new TalkNpcAction().TalkToNpcAsync(owner, CreateChaosMachine()).ConfigureAwait(false);

        Assert.That(owner.Attributes![Stats.CraftingBonusPercentage], Is.EqualTo(40));
        view.Verify(v => v.ShowCraftingBonusAsync(new CraftingBonusInformation(40, 0, 40)), Times.Once);
    }

    /// <summary>
    /// Tests the packet which the open source client gets, when the guild master of the castle owner opens the chaos
    /// machine, with the view plugins which the plugin manager selects for the client.
    /// </summary>
    [Test]
    public async ValueTask OpenSourceClientGetsTheCraftingBonusPacketAsync()
    {
        var (gameContext, _) = await CreateServerAsync(new CastleSiegeOwnerBenefitConfiguration { CraftingBonusPercentage = 40 }, isActive: true).ConfigureAwait(false);
        var (owner, output) = PlayerTestHelper.CreateRemotePlayer(gameContext, new ClientVersion(106, 3, ClientLanguage.English));
        await PlayerTestHelper.EnterWorldAsync(owner, PlayerTestHelper.CreateCharacter(gameContext)).ConfigureAwait(false);
        owner.GuildStatus = new GuildMemberStatus(OwnerGuildId, GuildPosition.GuildMaster);
        await owner.PlayerState.TryAdvanceToAsync(PlayerState.EnteredWorld).ConfigureAwait(false);
        await gameContext.AddPlayerAsync(owner).ConfigureAwait(false);

        await RunPeriodicTasksAsync(gameContext).ConfigureAwait(false);
        output.SetLength(0);
        await new TalkNpcAction().TalkToNpcAsync(owner, CreateChaosMachine()).ConfigureAwait(false);

        Assert.That(owner.ViewPlugIns.GetPlugIn<ICraftingBonusViewPlugIn>(), Is.InstanceOf<CraftingBonusViewPlugIn>());
        var packet = new byte[] { 0xC1, 10, 0xF4, 0x20, 40, 0, 0, 0, 40, 0 };
        Assert.That(output.ToArray().AsSpan().IndexOf(packet), Is.GreaterThanOrEqualTo(0), Convert.ToHexString(output.ToArray()));
    }

    /// <summary>
    /// Tests that the guild master of the castle owner doesn't pay the tax of the chaos machine, although its client shows
    /// the tax rate of the castle, which is the same for all players.
    /// </summary>
    [Test]
    public async ValueTask GuildMasterOfTheOwnerPaysNoChaosMachineTaxAsync()
    {
        var (gameContext, owner) = await CreateServerAsync(new CastleSiegeOwnerBenefitConfiguration { CraftingBonusPercentage = 40 }, isActive: true).ConfigureAwait(false);
        await RunPeriodicTasksAsync(gameContext).ConfigureAwait(false);
        CastleSiegeContextResolver.GetContext(owner)!.SiegeData.TaxChaos = 3;
        owner.Money = 9_000_000;
        await new TalkNpcAction().TalkToNpcAsync(owner, CreateChaosMachine()).ConfigureAwait(false);

        Assert.That(await new CastleSiegeTaxProvider().TryPayChaosCostAsync(owner, 8_000_000).ConfigureAwait(false), Is.True);
        Assert.That(owner.Money, Is.EqualTo(1_000_000));
    }

    /// <summary>
    /// Tests that the bonus of the castle owner is shown when the plugin was activated after the start of the server.
    /// The crafting dialog has to read the bonus from the same instance which applies it.
    /// </summary>
    [Test]
    public async ValueTask BonusIsShownWhenThePlugInIsActivatedAfterTheStartAsync()
    {
        var configuration = new CastleSiegeOwnerBenefitConfiguration { CraftingBonusPercentage = 40 };
        var (gameContext, owner) = await CreateServerAsync(configuration, isActive: false).ConfigureAwait(false);

        gameContext.PlugInManager.ApplyChangedConfiguration(typeof(PlugInConfiguration), BenefitPlugInId, CreatePlugInConfiguration(configuration, isActive: true));
        await RunPeriodicTasksAsync(gameContext).ConfigureAwait(false);

        Assert.That(
            gameContext.FeaturePlugIns.GetPlugIn<CastleSiegeOwnerBenefitPlugIn>(),
            Is.SameAs(gameContext.PlugInManager.GetActivePlugInsOf<IPeriodicTaskPlugIn>().OfType<CastleSiegeOwnerBenefitPlugIn>().Single()));
        Assert.That(owner.GetCraftingBonus(), Is.EqualTo(new CraftingBonusInformation(40, 0, 40)));
    }

    /// <summary>
    /// Tests that the configuration is applied when the plugin is activated together with a change of its configuration,
    /// as the admin panel saves it.
    /// </summary>
    [Test]
    public async ValueTask ConfigurationIsAppliedWhenThePlugInIsActivatedWithItAsync()
    {
        var (gameContext, owner) = await CreateServerAsync(new CastleSiegeOwnerBenefitConfiguration(), isActive: false).ConfigureAwait(false);

        var changedConfiguration = CreatePlugInConfiguration(new CastleSiegeOwnerBenefitConfiguration { CraftingBonusPercentage = 40 }, isActive: true);
        gameContext.PlugInManager.ApplyChangedConfiguration(typeof(PlugInConfiguration), BenefitPlugInId, changedConfiguration);
        await RunPeriodicTasksAsync(gameContext).ConfigureAwait(false);

        Assert.That(owner.Attributes![Stats.CraftingBonusPercentage], Is.EqualTo(40));
        Assert.That(owner.GetCraftingBonus(), Is.EqualTo(new CraftingBonusInformation(40, 0, 40)));
    }

    /// <summary>
    /// Tests that the bonus still applies after the player went back to the character selection and entered the world again,
    /// where it gets new attributes.
    /// </summary>
    [Test]
    public async ValueTask BonusStillAppliesAfterEnteringTheWorldAgainAsync()
    {
        var (gameContext, owner) = await CreateServerAsync(new CastleSiegeOwnerBenefitConfiguration { CraftingBonusPercentage = 40 }, isActive: true).ConfigureAwait(false);
        await RunPeriodicTasksAsync(gameContext).ConfigureAwait(false);
        var character = owner.SelectedCharacter!;
        var firstAttributes = owner.Attributes!;

        await owner.PlayerState.TryAdvanceToAsync(PlayerState.CharacterSelection).ConfigureAwait(false);
        await owner.SetSelectedCharacterAsync(null).ConfigureAwait(false);
        await owner.SetSelectedCharacterAsync(character).ConfigureAwait(false);
        owner.GuildStatus = new GuildMemberStatus(OwnerGuildId, GuildPosition.GuildMaster);
        await owner.PlayerState.TryAdvanceToAsync(PlayerState.EnteredWorld).ConfigureAwait(false);
        await RunPeriodicTasksAsync(gameContext).ConfigureAwait(false);

        Assert.That(owner.Attributes, Is.Not.SameAs(firstAttributes));
        Assert.That(owner.GetCraftingBonus(), Is.EqualTo(new CraftingBonusInformation(40, 0, 40)));
    }

    private static async ValueTask RunPeriodicTasksAsync(GameServerContext gameContext)
    {
        var periodicTasks = gameContext.PlugInManager.GetActivePlugInsOf<IPeriodicTaskPlugIn>().ToList();
        await periodicTasks.OfType<CastleSiegePlugIn>().Single().ExecuteTaskAsync(gameContext).ConfigureAwait(false);
        await periodicTasks.OfType<CastleSiegeOwnerBenefitPlugIn>().Single().ExecuteTaskAsync(gameContext).ConfigureAwait(false);
    }

    private static PlugInConfiguration CreatePlugInConfiguration(CastleSiegeOwnerBenefitConfiguration configuration, bool isActive)
    {
        var plugInConfiguration = new PlugInConfiguration { TypeId = BenefitPlugInId, IsActive = isActive };
        plugInConfiguration.SetConfiguration(configuration, null);
        return plugInConfiguration;
    }

    private static NonPlayerCharacter CreateChaosMachine()
    {
        var definition = new Mock<MonsterDefinition>();
        definition.SetupAllProperties();
        definition.Setup(d => d.ItemCraftings).Returns(new List<ItemCrafting> { new() });
        definition.Object.NpcWindow = NpcWindow.ChaosMachine;
        return new NonPlayerCharacter(null!, definition.Object, null!);
    }

    private static async ValueTask<(GameServerContext GameContext, Player Owner)> CreateServerAsync(CastleSiegeOwnerBenefitConfiguration configuration, bool isActive)
    {
        var persistenceContextProvider = new InMemoryPersistenceContextProvider();
        BasicModel.GameConfiguration gameConfiguration;
        Guid persistentOwnerGuildId;
        using (var persistenceContext = persistenceContextProvider.CreateNewContext())
        {
            gameConfiguration = persistenceContext.CreateNew<BasicModel.GameConfiguration>();
            gameConfiguration.MaximumInventoryMoney = int.MaxValue;
            var normalMap = persistenceContext.CreateNew<BasicModel.GameMapDefinition>();
            normalMap.Number = 0;
            normalMap.TerrainData = new byte[65_539];
            gameConfiguration.Maps.Add(normalMap);
            var siegeMap = persistenceContext.CreateNew<BasicModel.GameMapDefinition>();
            siegeMap.Number = 30;
            siegeMap.TerrainData = new byte[65_539];
            gameConfiguration.Maps.Add(siegeMap);

            var castleSiegeConfiguration = persistenceContext.CreateNew<BasicModel.CastleSiegeConfiguration>();
            castleSiegeConfiguration.Enabled = true;
            castleSiegeConfiguration.CastleSiegeMapDefinition = siegeMap;
            castleSiegeConfiguration.StateSchedule.Add(new BasicModel.CastleSiegeStateScheduleEntry { State = CastleSiegeState.Ready, DayOfWeek = DayOfWeek.Monday });
            castleSiegeConfiguration.StateSchedule.Add(new BasicModel.CastleSiegeStateScheduleEntry { State = CastleSiegeState.Start, DayOfWeek = DayOfWeek.Tuesday });
            gameConfiguration.CastleSiegeConfiguration = castleSiegeConfiguration;

            var ownerGuild = persistenceContext.CreateNew<BasicModel.Guild>();
            ownerGuild.Name = "Teste";
            persistentOwnerGuildId = ownerGuild.Id;
            var siegeData = persistenceContext.CreateNew<BasicModel.CastleSiegeData>();
            siegeData.OwnerGuildId = persistentOwnerGuildId;
            siegeData.IsOccupied = true;
            await persistenceContext.SaveChangesAsync().ConfigureAwait(false);
        }

        // The guild has no alliance, so its own guild is the "alliance master".
        var guildServer = new Mock<IGuildServer>();
        guildServer
            .Setup(server => server.GetPersistentGuildIdAsync(OwnerGuildId))
            .Returns(new ValueTask<Guid?>(persistentOwnerGuildId));
        guildServer
            .Setup(server => server.GetPersistentAllianceMasterGuildIdAsync(OwnerGuildId))
            .Returns(new ValueTask<Guid?>(persistentOwnerGuildId));

        var plugInManager = new PlugInManager(new List<PlugInConfiguration> { CreatePlugInConfiguration(configuration, isActive) }, NullLoggerFactory.Instance, null, null);

        var mapInitializer = new MapInitializer(gameConfiguration, new NullLogger<MapInitializer>(), NullDropGenerator.Instance, null);
        var gameContext = new GameServerContext(
            new BasicModel.GameServerDefinition
            {
                GameConfiguration = gameConfiguration,
                ServerConfiguration = new BasicModel.GameServerConfiguration(),
            },
            guildServer.Object,
            new Mock<IEventPublisher>().Object,
            new Mock<ILoginServer>().Object,
            new Mock<IFriendServer>().Object,
            persistenceContextProvider,
            mapInitializer,
            NullLoggerFactory.Instance,
            plugInManager,
            NullDropGenerator.Instance,
            new ConfigurationChangeMediator());
        mapInitializer.PlugInManager = gameContext.PlugInManager;
        mapInitializer.PathFinderPool = gameContext.PathFinderPool;

        var owner = await PlayerTestHelper.CreatePlayerAsync(gameContext).ConfigureAwait(false);
        owner.GuildStatus = new GuildMemberStatus(OwnerGuildId, GuildPosition.GuildMaster);
        await owner.PlayerState.TryAdvanceToAsync(PlayerState.EnteredWorld).ConfigureAwait(false);
        await gameContext.AddPlayerAsync(owner).ConfigureAwait(false);
        return (gameContext, owner);
    }
}
