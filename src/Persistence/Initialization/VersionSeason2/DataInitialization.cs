// <copyright file="DataInitialization.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.VersionSeason2;

using System.Runtime.InteropServices;
using Microsoft.Extensions.Logging;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.GameLogic.CashShop;
using MUnique.OpenMU.GameLogic.Gens;
using MUnique.OpenMU.GameLogic.LuckyCoins;
using MUnique.OpenMU.GameLogic.MiniGames.Doppelganger;
using MUnique.OpenMU.GameLogic.MiniGames.ImperialGuardian;
using MUnique.OpenMU.GameLogic.MuHelper;
using MUnique.OpenMU.GameLogic.PlugIns.AutomaticEvents;
using MUnique.OpenMU.GameLogic.PlugIns.AutoPick;
using MUnique.OpenMU.GameLogic.PlugIns.ChatCommands;
using MUnique.OpenMU.GameLogic.PlugIns.DailyReward;
using MUnique.OpenMU.GameLogic.PlugIns.InvasionEvents;
using MUnique.OpenMU.GameLogic.PlugIns.PeriodicTasks;
using MUnique.OpenMU.GameLogic.PlugIns.PvpEvents;
using MUnique.OpenMU.GameLogic.PlugIns.StartItems;
using MUnique.OpenMU.GameLogic.Resets;
using MUnique.OpenMU.Network.PlugIns;
using MUnique.OpenMU.Persistence.Initialization.Updates;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// Provides initial data for Season 2, for the client version 1.02c.
/// </summary>
[Guid("6E2B8F4A-3C1D-4A57-9B0E-52D7C8A1F3B6")]
[PlugIn]
[Display(Name = nameof(PlugInResources.DataInitializationSeason2_Name), Description = nameof(PlugInResources.DataInitializationSeason2_Description), ResourceType = typeof(PlugInResources))]
public class DataInitialization : VersionSeasonSix.DataInitialization, IDataInitializationPlugIn
{
    /// <summary>
    /// The chat commands which add stat points. They are disabled by default, but common on season 2 servers.
    /// </summary>
    private static readonly Type[] AddStatChatCommands =
    [
        typeof(AddStrengthStatChatCommandPlugIn),
        typeof(AddAgilityStatChatCommandPlugIn),
        typeof(AddVitalityStatChatCommandPlugIn),
        typeof(AddEnergyStatChatCommandPlugIn),
        typeof(AddCommandStatChatCommandPlugIn),
    ];

    /// <summary>
    /// The level which is required for a reset on this server.
    /// </summary>
    private const int ResetLevel = 350;

    /// <summary>
    /// The index of the Crywolf warp, as the season 6 data defines it.
    /// </summary>
    private const ushort CrywolfWarpIndex = 26;

    /// <summary>
    /// The index of the warp to the Valley of Loren, as the former server and the client data define it.
    /// </summary>
    private const ushort ValleyOfLorenWarpIndex = 24;

    /// <summary>
    /// The index of the warp to the Barracks of Balgass, which no other warp uses.
    /// </summary>
    private const ushort BarracksWarpIndex = 35;

    /// <summary>
    /// The features which were introduced after season 2. The season 6 client shows them, but a season 2 server doesn't offer them.
    /// </summary>
    private static readonly Type[] FeaturesOfLaterSeasons =
    [
        typeof(GensFeaturePlugIn),
        typeof(LuckyCoinFeaturePlugIn),
        typeof(DoppelgangerFeaturePlugIn),
        typeof(ImperialGuardianFeaturePlugIn),

        // No extended vault and no inventory extensions: the vault has pages instead (VaultPagesFeaturePlugIn).
        typeof(VaultExtensionDeliveryPlugIn),
        typeof(InventoryExtensionDeliveryPlugIn),
    ];

    /// <summary>
    /// The listener ports of the connect servers by the season of their client. The season 6 client is the main client
    /// of the server, so it gets the usual port.
    /// </summary>
    private static readonly IReadOnlyDictionary<byte, int> ConnectServerPortsBySeason = new Dictionary<byte, int>
    {
        [6] = 44405,
        [2] = 44406,
        [106] = 44407,
    };

    private readonly IPersistenceContextProvider _persistenceContextProvider;

    /// <summary>
    /// Initializes a new instance of the <see cref="DataInitialization" /> class.
    /// </summary>
    /// <param name="persistenceContextProvider">The persistence context provider.</param>
    /// <param name="loggerFactory">The logger factory.</param>
    public DataInitialization(IPersistenceContextProvider persistenceContextProvider, ILoggerFactory loggerFactory)
        : base(persistenceContextProvider, loggerFactory)
    {
        this._persistenceContextProvider = persistenceContextProvider;
    }

    /// <summary>
    /// Gets the identifier, by which the initialization is selected.
    /// </summary>
    public static new string Id => "season2";

    /// <inheritdoc />
    public override string Key => Id;

    /// <inheritdoc />
    public override string Caption => "1.02c - Season 2";

    /// <inheritdoc/>
    protected override IInitializer GameConfigurationInitializer => new GameConfigurationInitializer(this.Context, this.GameConfiguration);

    /// <inheritdoc />
    async Task IDataInitializationPlugIn.CreateInitialDataAsync(byte numberOfGameServers, bool createTestAccounts)
    {
        await this.CreateInitialDataAsync(numberOfGameServers, createTestAccounts).ConfigureAwait(false);
        await this.ApplySeason2DefaultsAsync().ConfigureAwait(false);
    }

    /// <inheritdoc />
    /// <remarks>
    /// Besides the client of Season 2, the clients of Season 6 are supported, too. The game content stays restricted
    /// to Season 2, so a Season 6 client can be used to play it until a 1.02c client is available.
    /// The ports of the connect servers are set by <see cref="ApplySeason2DefaultsAsync"/>: 44405 for the Season 6 client,
    /// 44406 for the Season 2 client and 44407 for the open source client.
    /// </remarks>
    protected override void CreateGameClientDefinition()
    {
        base.CreateGameClientDefinition();

        var season2Client = this.Context.CreateNew<GameClientDefinition>();
        season2Client.SetGuid(0x102C);
        season2Client.Season = 2;
        season2Client.Episode = 0;
        season2Client.Language = ClientLanguage.English;

        // "1.02c" in the notation of the other clients, e.g. "1.04d" = "10404".
        // Still to be confirmed with the main.exe of the client.
        season2Client.Version = "10203"u8.ToArray();

        // To be replaced by the serial of the main.exe of the client; it can be changed in the admin panel, too.
        season2Client.Serial = "k1Pk2jcET48mxL3b"u8.ToArray();
        season2Client.Description = "Season 2 Client (1.02c)";
    }

    /// <summary>
    /// Applies the settings which a season 2 server needs, after the data was created.
    /// </summary>
    /// <remarks>
    /// The modified 1.02c clients of private servers send their own packets to the connect server,
    /// e.g. for their anti-hack, so the connect server of the season 2 client ignores unknown packets
    /// instead of disconnecting the client.
    /// </remarks>
    private async ValueTask ApplySeason2DefaultsAsync()
    {
        using var context = this._persistenceContextProvider.CreateNewContext();
        foreach (var connectServer in await context.GetAsync<ConnectServerDefinition>().ConfigureAwait(false))
        {
            if (connectServer.Client?.Season == 2)
            {
                connectServer.DisconnectOnUnknownPacket = false;
            }
        }

        foreach (var connectServer in await context.GetAsync<ConnectServerDefinition>().ConfigureAwait(false))
        {
            if (connectServer.Client is { } client && ConnectServerPortsBySeason.TryGetValue(client.Season, out var port))
            {
                connectServer.ClientListenerPort = port;
            }
        }

        var gameConfiguration = (await context.GetAsync<GameConfiguration>().ConfigureAwait(false)).First();
        var activePlugIns = AddStatChatCommands.Append(typeof(MuHelperFeaturePlugIn)).Append(typeof(ResetFeaturePlugIn)).Append(typeof(ResetExperiencePlugIn)).Append(typeof(StartItemsPlugIn)).Append(typeof(ReAddChatCommandPlugIn)).Append(typeof(AutoPickPlugIn)).Append(typeof(AutoPickChatCommandPlugIn)).Append(typeof(OfflineStoreChatCommandPlugIn)).Append(typeof(DailyRewardChatCommandPlugIn)).Append(typeof(QuizPlugIn)).Append(typeof(QuizAnswerChatCommandPlugIn)).Append(typeof(OnlineLotteryPlugIn)).Append(typeof(ItemRainPlugIn)).Append(typeof(TeamVsTeamPlugIn)).Append(typeof(TeamVsTeamChatCommandPlugIn)).Append(typeof(ArenaPlugIn)).Append(typeof(ArenaChatCommandPlugIn)).Append(typeof(ClassArenaPlugIn)).Append(typeof(ClassArenaChatCommandPlugIn)).Append(typeof(KingOfMuPlugIn)).Append(typeof(KingOfMuChatCommandPlugIn)).Select(type => type.GUID).ToHashSet();
        var inactivePlugIns = FeaturesOfLaterSeasons.Select(type => type.GUID).ToHashSet();
        foreach (var plugInConfiguration in gameConfiguration.PlugInConfigurations)
        {
            if (activePlugIns.Contains(plugInConfiguration.TypeId))
            {
                plugInConfiguration.IsActive = true;
            }
            else if (inactivePlugIns.Contains(plugInConfiguration.TypeId))
            {
                plugInConfiguration.IsActive = false;
            }
            else
            {
                // keep the default.
            }
        }

        // The MU helper is free and available for all levels on this server.
        var muHelperPlugIn = gameConfiguration.PlugInConfigurations.First(c => c.TypeId == typeof(MuHelperFeaturePlugIn).GUID);
        var muHelperConfiguration = new MuHelperConfiguration
        {
            CostPerStage = new List<int>(),
            MinLevel = 1,
            MaxLevel = gameConfiguration.MaximumLevel,
        };
        muHelperPlugIn.SetConfiguration(muHelperConfiguration, null);

        // The reset is available from level 350 on and starts again at level 1, without a logout like on current servers.
        // The other values are the defaults of the reset feature.
        var resetPlugIn = gameConfiguration.PlugInConfigurations.First(c => c.TypeId == typeof(ResetFeaturePlugIn).GUID);

        // The points of a reset are summed up over all resets, by the tiers of the former server (VIP in parentheses):
        // 400 (500) up to the 50th reset, 250 (350) up to the 150th and 150 (250) afterwards.
        resetPlugIn.SetConfiguration(
            new ResetConfiguration
            {
                RequiredLevel = ResetLevel,
                LevelAfterReset = 1,
                LogOut = false,
                VipKeepsPosition = true,
                KeepCommand = true,
                ReplacePointsPerReset = true,
                PointsTiers =
                [
                    new() { MinimumResetCount = 1, PointsGranted = 400, VipPointsGranted = 500 },
                    new() { MinimumResetCount = 51, PointsGranted = 250, VipPointsGranted = 350 },
                    new() { MinimumResetCount = 151, PointsGranted = 150, VipPointsGranted = 250 },
                ],
            },
            null);

        // The start items of the former server: a set +9 with three excellent options and a weapon, for 7 days.
        gameConfiguration.PlugInConfigurations.First(c => c.TypeId == typeof(StartItemsPlugIn).GUID)
            .SetConfiguration(new StartItemsConfiguration { Items = CreateStartItems() }, null);

        // The schedules of the former server: blood castle at every even hour, devil square half an hour later,
        // chaos castle at every odd hour, and the invasions every four hours.
        var evenHours = Enumerable.Range(0, 12).Select(h => h * 2).ToList();
        SetTimetable(gameConfiguration, typeof(BloodCastleStartPlugIn), evenHours.Select(h => new TimeOnly(h, 0)));
        SetTimetable(gameConfiguration, typeof(DevilSquareStartPlugIn), evenHours.Select(h => new TimeOnly(h, 30)));
        SetTimetable(gameConfiguration, typeof(ChaosCastleStartPlugIn), evenHours.Select(h => new TimeOnly(h + 1, 0)));
        var everyFourHours = Enumerable.Range(0, 6).Select(h => h * 4).ToList();
        SetTimetable(gameConfiguration, typeof(RedDragonInvasionPlugIn), everyFourHours.Select(h => new TimeOnly(h, 15)));
        SetTimetable(gameConfiguration, typeof(GoldenInvasionPlugIn), everyFourHours.Select(h => new TimeOnly(h, 25)));
        SetTimetable(gameConfiguration, typeof(WhiteWizardInvasionPlugIn), everyFourHours.Select(h => new TimeOnly(h, 50)));

        // The custom jewels of level, skill, luck, additional, excellent, ancient, full and wing (prizes of the roulette).
        AddSeason2CustomJewelsPlugIn.AddJewelItems(context, gameConfiguration);

        // The chaos machine makes and takes no wings of the summoner and the rage fighter, which season 2 doesn't have.
        await UpdateSeason2WingMixesPlugIn.RemoveNonSeason2WingsAsync(context, gameConfiguration).ConfigureAwait(false);

        // Agility keeps making characters faster, like on the servers of the former main.
        UpdateSeason2SpeedLimitsPlugIn.RaiseSpeedLimits(gameConfiguration);

        // The combat formulas of the MuAegis server, for characters with up to 32767 points in each stat.
        UpdateSeason2CombatFormulasPlugIn.ApplyFormulas(context, gameConfiguration);

        // The cash shop sells VIP passes, lucky coins, seals and the boxes of Kundun for WCoin (C).
        CashShopInitializer.ApplySettings(context, gameConfiguration);

        // The talismans of the wings choose the wing of the mixes of the wings.
        AddSeason2WingTalismansPlugIn.AddTalismans(context, gameConfiguration);

        // Season 2 has the potions of health, mana and the antidote, but no potions of the shield (SD).
        await UpdateSeason2NoShieldPotionsPlugIn.RemoveShieldPotionsAsync(context, gameConfiguration).ConfigureAwait(false);

        // The warp list (the move window and /move) only lists the maps of season 2, and no portal of a map of season 2
        // leads into a map of a later season, e.g. the one of Atlans to Elbeland.
        await UpdateSeason2NoWaysIntoLaterMapsPlugIn.RemoveWaysIntoInactiveMapsAsync(context, gameConfiguration).ConfigureAwait(false);

        // The players duel where they are; the duel arena is available, too, when its plug-in is activated.
        UpdateSeason2DuelPlugIn.ConfigureDuels(context, gameConfiguration);

        // Crywolf, the Valley of Loren and the Barracks are in the move window, too; the first two with the
        // values of the former server, the Barracks for high level characters.
        if (gameConfiguration.WarpList.FirstOrDefault(w => w.Index == CrywolfWarpIndex) is { } crywolf)
        {
            crywolf.IsWarpable = true;
            crywolf.Costs = 0;
            crywolf.LevelRequirement = UpdateSeason2WarpLevelsPlugIn.CrywolfLevel;
        }

        AddWarp(context, gameConfiguration, ValleyOfLorenWarpIndex, "Loren", 0, UpdateSeason2WarpLevelsPlugIn.ValleyOfLorenLevel, mapNumber: 30, x: 131, y: 92);
        AddWarp(context, gameConfiguration, BarracksWarpIndex, "Barracks", 15000, 300, mapNumber: 41, x: 29, y: 79);

        // The towns of the start, Lorencia and Noria, can be warped to from the first level.
        foreach (var town in gameConfiguration.WarpList.Where(w => UpdateSeason2WarpLevelsPlugIn.TownWarpIndexes.Contains(w.Index)))
        {
            town.LevelRequirement = UpdateSeason2WarpLevelsPlugIn.TownLevel;
        }

        // The NPCs and monster spots of the maps, as configured on a former server of the owner.
        await MonsterSetBaseImporter.ImportEmbeddedFilesAsync(context, gameConfiguration).ConfigureAwait(false);

        // The pens of the Arena are leveling spots, which the players can walk into and out of, while their monsters stay inside.
        UpdateSeason2ArenaPensPlugIn.OpenPensAndConfineSpots(gameConfiguration);

        // The items which the NPCs sell, as configured on the same server.
        await ShopImporter.ImportEmbeddedFilesAsync(context, gameConfiguration).ConfigureAwait(false);

        // The stores which no shop file replaces sell the stackable potions in full stacks, too.
        foreach (var storeItem in gameConfiguration.Monsters
                     .Where(m => m.MerchantStore is not null)
                     .SelectMany(m => m.MerchantStore!.Items)
                     .Where(i => i.Definition is { Group: 14 } definition && definition.Durability > 1 && i.Durability < definition.Durability
                                 && VersionSeason2.GameConfigurationInitializer.IsStackedPotion(definition)))
        {
            storeItem.Durability = storeItem.Definition!.Durability;
        }

        // The drops of the monsters, the items of the box of luck and the item rewards of blood castle, chaos castle and
        // devil square, as configured on the same server. They replace the drops of this initialization for the same items.
        await DropImporter.ImportEmbeddedFilesAsync(context, gameConfiguration).ConfigureAwait(false);

        // Season 2 has no events of the master level: neither the merchants, the rewards nor the drops of the
        // monsters give their tickets or the items of these tickets.
        await UpdateSeason2MasterEventsPlugIn.RemoveMasterEventsAsync(context, gameConfiguration).ConfigureAwait(false);

        // The Illusion Temple is switched off, with its schedule, its NPC, its tickets and the items of the tickets.
        UpdateSeason2NoIllusionTemplePlugIn.DeactivateIllusionTemple(gameConfiguration);

        // Kundun, Erohim, the dragon and wizard of the invasions and the stronger golden monsters are fights for full characters.
        UpdateSeason2BossStrengthPlugIn.StrengthenBosses(context, gameConfiguration);
        await UpdateSeason2BossBalancePlugIn.BalanceBossesAsync(context, gameConfiguration).ConfigureAwait(false);
        UpdateSeason2NightmareHealthPlugIn.LowerHealth(gameConfiguration);
        UpdateSeason2NightmareDefensePlugIn.LowerDefense(context, gameConfiguration);

        // WCoin (C) in personal stores and trades, and a lower success rate at the chaos machine after a lost Crywolf battle.
        UpdateSeason2ShopCoinsAndCrywolfPenaltyPlugIn.ActivateCoinsAndPenalty(context, gameConfiguration);

        await context.SaveChangesAsync().ConfigureAwait(false);
    }

    /// <summary>
    /// Adds a warp to the spawn gate of a map at the given coordinates, unless the warp list has one with the index.
    /// </summary>
    private static void AddWarp(IContext context, GameConfiguration gameConfiguration, ushort index, string name, int costs, int levelRequirement, byte mapNumber, byte x, byte y)
    {
        var gate = gameConfiguration.Maps.FirstOrDefault(m => m.Number == mapNumber)?.ExitGates.FirstOrDefault(g => g.X1 == x && g.Y1 == y);
        if (gate is null || gameConfiguration.WarpList.Any(w => w.Index == index))
        {
            return;
        }

        var warp = context.CreateNew<WarpInfo>();
        warp.Index = index;
        warp.Name = name;
        warp.Costs = costs;
        warp.LevelRequirement = levelRequirement;
        warp.Gate = gate;
        warp.IsWarpable = true;
        gameConfiguration.WarpList.Add(warp);
    }

    /// <summary>
    /// Sets the timetable of a periodic plugin, keeping the other values of its configuration.
    /// The configuration is changed as JSON, because it may reference other objects, e.g. the monsters of an invasion.
    /// </summary>
    private static void SetTimetable(GameConfiguration gameConfiguration, Type plugInType, IEnumerable<TimeOnly> times)
    {
        if (gameConfiguration.PlugInConfigurations.FirstOrDefault(c => c.TypeId == plugInType.GUID) is not { CustomConfiguration: { } json } plugInConfiguration
            || System.Text.Json.Nodes.JsonNode.Parse(json) is not System.Text.Json.Nodes.JsonObject configuration)
        {
            return;
        }

        var values = new System.Text.Json.Nodes.JsonArray(times.Select(t => (System.Text.Json.Nodes.JsonNode?)t.ToString("HH:mm:ss", System.Globalization.CultureInfo.InvariantCulture)).ToArray());
        if (configuration["Timetable"] is System.Text.Json.Nodes.JsonObject { } wrapped && wrapped.ContainsKey("$values"))
        {
            wrapped["$values"] = values;
        }
        else
        {
            configuration["Timetable"] = values;
        }

        plugInConfiguration.CustomConfiguration = configuration.ToJsonString();
    }

    /// <summary>
    /// Creates the start items of the former server for each class: a set +9 with the excellent options 3, 4 and 5
    /// (bits 2 to 4), and a weapon +9 with the same options, each for 7 days.
    /// </summary>
    private static List<StartItem> CreateStartItems()
    {
        const byte excellentOptions = 0b0001_1100;
        const int durationDays = 7;
        const byte level = 9;
        var items = new List<StartItem>();

        // The class number, the number of its armor set and its weapon (group, number).
        (byte Class, short Set, byte WeaponGroup, short WeaponNumber, bool WithHelm)[] kits =
        [
            (0, 3, 5, 5, true), // dark wizard: legendary set, legendary staff
            (4, 1, 0, 14, true), // dark knight: dragon set, lightning sword
            (8, 14, 4, 5, true), // elf: guardian set, silver bow
            (12, 1, 0, 14, false), // magic gladiator: dragon set without helm, lightning sword
            (16, 25, 2, 8, true), // dark lord: dark steel set, great scepter
        ];
        foreach (var kit in kits)
        {
            for (byte group = kit.WithHelm ? (byte)7 : (byte)8; group <= 11; group++)
            {
                items.Add(new StartItem { CharacterClassNumber = kit.Class, ItemGroup = group, ItemNumber = kit.Set, Level = level, ExcellentOptions = excellentOptions, DurationDays = durationDays });
            }

            items.Add(new StartItem { CharacterClassNumber = kit.Class, ItemGroup = kit.WeaponGroup, ItemNumber = kit.WeaponNumber, Level = level, Skill = true, ExcellentOptions = excellentOptions, DurationDays = durationDays });
        }

        return items;
    }
}
