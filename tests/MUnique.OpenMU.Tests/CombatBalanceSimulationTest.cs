// <copyright file="CombatBalanceSimulationTest.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Tests;

using System.IO;
using System.Text;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using MUnique.OpenMU.DataModel;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.DataModel.Configuration.Items;
using MUnique.OpenMU.DataModel.Entities;
using MUnique.OpenMU.GameLogic;
using MUnique.OpenMU.GameLogic.Attributes;
using MUnique.OpenMU.GameLogic.DamageRates;
using MUnique.OpenMU.GameLogic.NPC;
using MUnique.OpenMU.GameLogic.Views.Inventory;
using MUnique.OpenMU.GameServer;
using MUnique.OpenMU.GameServer.RemoteView;
using MUnique.OpenMU.Interfaces;
using MUnique.OpenMU.Network.PlugIns;
using MUnique.OpenMU.Persistence;
using MUnique.OpenMU.Persistence.InMemory;
using MUnique.OpenMU.PlugIns;
using BasicModel = MUnique.OpenMU.Persistence.BasicModel;

/// <summary>
/// Simulates the combat of characters of the Season 2 server with 32767 points in each stat, level 400, the strongest items of
/// their class +15 with all excellent options, luck, skill, the highest additional option, the jewel of harmony option and
/// the level 380 option where the item has them, and a wing of the third level +15 with all its options. It writes a table of
/// the damage of each class with its skill against each class (with the shield, SD) and against the strongest monsters, and
/// how many hits kill them, so that the rates can be balanced (<see cref="DamageRatesConfiguration"/>).
/// </summary>
[TestFixture]
[Category("Simulation")]
public sealed class CombatBalanceSimulationTest
{
    private const short Level = 400;

    private const int Stat = 32767;

    private const int Hits = 400;

    // The second classes of season 2 and their skill: soul master (evil spirit), blade knight (death stab), muse elf
    // (triple shot), magic gladiator (power slash) and dark lord (fire burst).
    private static readonly (string Name, byte ClassNumber, short Skill, byte Weapon, short Wing)[] Classes =
    [
        ("SM", 2, 9, 5, 37),
        ("BK", 6, 43, 0, 36),
        ("ME", 10, 24, 4, 38),
        ("MG", 12, 56, 0, 39),
        ("DL", 16, 61, 2, 40),
    ];

    // The strongest monsters of season 2: Kundun, the Balrog, the Red Dragon, the Death Beam Knight, and the Golden Dragon and Soldier, Nightmare and Balgass.
    private static readonly short[] Monsters = [275, 38, 44, 63, 79, 54, 361, 349];

    private GameServerContext _gameContext = null!;
    private GameConfiguration _configuration = null!;

    /// <summary>
    /// Creates the Season 2 data and a game server context.
    /// </summary>
    [OneTimeSetUp]
    public async Task SetUpAsync()
    {
        var contextProvider = new InMemoryPersistenceContextProvider();
        // Through the plugin interface, which applies the defaults of season 2 after the data of season 6.
        IDataInitializationPlugIn initialization = new Persistence.Initialization.VersionSeason2.DataInitialization(contextProvider, NullLoggerFactory.Instance);
        await initialization.CreateInitialDataAsync(1, false).ConfigureAwait(false);
        using var context = contextProvider.CreateNewConfigurationContext();
        this._configuration = (await context.GetAsync<GameConfiguration>().ConfigureAwait(false)).First();
        var dropGenerator = new DefaultDropGenerator(this._configuration, Rand.GetRandomizer());
        var mapInitializer = new MapInitializer(this._configuration, new NullLogger<MapInitializer>(), dropGenerator, null);
        this._gameContext = new GameServerContext(
            new BasicModel.GameServerDefinition
            {
                GameConfiguration = this._configuration,
                ServerConfiguration = new BasicModel.GameServerConfiguration(),
                ExperienceRate = 1,
            },
            new Mock<IGuildServer>().Object,
            new Mock<IEventPublisher>().Object,
            new Mock<ILoginServer>().Object,
            new Mock<IFriendServer>().Object,
            contextProvider,
            mapInitializer,
            NullLoggerFactory.Instance,
            new PlugInManager(this._configuration.PlugInConfigurations.ToList(), NullLoggerFactory.Instance, null, null),
            dropGenerator,
            new ConfigurationChangeMediator());
        mapInitializer.PlugInManager = this._gameContext.PlugInManager;
        mapInitializer.PathFinderPool = this._gameContext.PathFinderPool;
        this._gameContext.StopPeriodicTasks();
        if (this._gameContext.FeaturePlugIns.GetPlugIn<DamageRatesPlugIn>() is { Configuration: null } damageRates)
        {
            damageRates.Configuration = new DamageRatesConfiguration();
        }
    }

    /// <summary>
    /// Disposes the game server context.
    /// </summary>
    [OneTimeTearDown]
    public async Task TearDownAsync()
    {
        await this._gameContext.DisposeAsync().ConfigureAwait(false);
    }

    /// <summary>
    /// Simulates the hits and writes the table; the file of the environment variable COMBAT_SIMULATION_OUTPUT gets it, too.
    /// </summary>
    [Test]
    public async ValueTask SimulateAsync()
    {
        var players = new List<(string Name, Player Player, SkillEntry Skill)>();
        foreach (var (name, classNumber, skill, weapon, wing) in Classes)
        {
            players.Add(await this.CreatePlayerAsync(name, classNumber, skill, weapon, wing).ConfigureAwait(false));
        }

        var table = new StringBuilder();
        table.AppendLine("Per character: health, shield (SD), defense, defense rate, attack speed / magic speed, skill multiplier.");
        table.AppendLine();
        table.AppendLine("| Class | Health | SD | Defense | Defense rate | Speeds | Skill multiplier |");
        table.AppendLine("|---|---|---|---|---|---|---|");
        foreach (var (name, player, _) in players)
        {
            var a = player.Attributes!;
            table.AppendLine($"| {name} | {a[Stats.MaximumHealth]:0} | {a[Stats.MaximumShield]:0} | {a[Stats.DefensePvp]:0} | {a[Stats.DefenseRatePvp]:0} | {a[Stats.AttackSpeed]:0} / {a[Stats.MagicSpeed]:0} | {a[Stats.SkillMultiplier]:0.00} |");
        }

        table.AppendLine();
        table.AppendLine("PvP: the average damage of a hit of the attacker's skill (health + SD), and how many hits kill (health + SD).");
        table.AppendLine();
        table.AppendLine("| Attacker \\ Defender | " + string.Join(" | ", players.Select(p => p.Name)) + " |");
        table.AppendLine("|---|" + string.Join(string.Empty, players.Select(_ => "---|")));
        foreach (var attacker in players)
        {
            var cells = new List<string>();
            foreach (var defender in players)
            {
                var damage = await AverageDamageAsync(attacker.Player, defender.Player, attacker.Skill).ConfigureAwait(false);
                var pool = defender.Player.Attributes![Stats.MaximumHealth] + defender.Player.Attributes[Stats.MaximumShield];
                cells.Add(damage > 0 ? $"{damage:0} ({Math.Ceiling(pool / damage):0})" : "0");
                Assert.That(damage, Is.GreaterThanOrEqualTo(0));
            }

            table.AppendLine($"| {attacker.Name} | " + string.Join(" | ", cells) + " |");
        }

        table.AppendLine();
        table.AppendLine("PvP of the blade knight with combos: the hit which ends a combo (it adds (strength + agility + energy) / 2 before the rates), and the average of a hit in a chain of combos, in which every third hit ends one.");
        table.AppendLine();
        table.AppendLine("| Blade knight \\ Defender | " + string.Join(" | ", players.Select(p => p.Name)) + " |");
        table.AppendLine("|---|" + string.Join(string.Empty, players.Select(_ => "---|")));
        var knight = players.Single(p => p.Name == "BK");
        var comboCells = new List<string>();
        var chainCells = new List<string>();
        foreach (var defender in players)
        {
            var normal = await AverageDamageAsync(knight.Player, defender.Player, knight.Skill).ConfigureAwait(false);
            var combo = await AverageDamageAsync(knight.Player, defender.Player, knight.Skill, true).ConfigureAwait(false);
            var chain = ((2 * normal) + combo) / 3;
            var pool = defender.Player.Attributes![Stats.MaximumHealth] + defender.Player.Attributes[Stats.MaximumShield];
            comboCells.Add($"{combo:0}");
            chainCells.Add($"{chain:0} ({Math.Ceiling(pool / chain):0})");
        }

        table.AppendLine("| Combo hit | " + string.Join(" | ", comboCells) + " |");
        table.AppendLine("| Average in combos (hits to kill) | " + string.Join(" | ", chainCells) + " |");

        table.AppendLine();
        table.AppendLine("PvM: the average damage of a hit against the monster, and how many hits kill it.");
        table.AppendLine();
        var monsters = new List<(string Name, Monster Monster)>();
        foreach (var number in Monsters)
        {
            if (this._configuration.Monsters.FirstOrDefault(m => m.Number == number) is { } definition)
            {
                if (await this.SpawnMonsterAsync(definition).ConfigureAwait(false) is { } monster)
                {
                    monsters.Add((definition.Designation, monster));
                }
            }
        }

        table.AppendLine("| Attacker \\ Monster | " + string.Join(" | ", monsters.Select(m => $"{m.Name} ({m.Monster.Attributes[Stats.MaximumHealth]:0})")) + " |");
        table.AppendLine("|---|" + string.Join(string.Empty, monsters.Select(_ => "---|")));
        foreach (var attacker in players)
        {
            var cells = new List<string>();
            foreach (var (_, monster) in monsters)
            {
                var damage = await AverageDamageAsync(attacker.Player, monster, attacker.Skill).ConfigureAwait(false);
                cells.Add(damage > 0 ? $"{damage:0} ({Math.Ceiling(monster.Attributes[Stats.MaximumHealth] / damage):0})" : "0");
            }

            table.AppendLine($"| {attacker.Name} | " + string.Join(" | ", cells) + " |");
        }

        table.AppendLine();
        table.AppendLine("Monster against player: the chance to hit, and the average damage of a hit (health + SD) in relation to the health.");
        table.AppendLine();
        table.AppendLine("| Monster \\ Defender | " + string.Join(" | ", players.Select(p => p.Name)) + " |");
        table.AppendLine("|---|" + string.Join(string.Empty, players.Select(_ => "---|")));
        foreach (var (name, monster) in monsters)
        {
            var cells = new List<string>();
            foreach (var defender in players)
            {
                var damages = new List<double>();
                for (var i = 0; i < Hits; i++)
                {
                    var hit = await monster.CalculateDamageAsync(defender.Player, null, false).ConfigureAwait(false);
                    damages.Add(hit.HealthDamage + hit.ShieldDamage);
                }

                var landed = damages.Where(d => d > 0).DefaultIfEmpty(0).ToList();
                var health = defender.Player.Attributes![Stats.MaximumHealth];
                cells.Add($"{100.0 * damages.Count(d => d > 0) / Hits:0}%: {landed.Average():0} ({100 * landed.Average() / health:0.0}% of health)");
            }

            table.AppendLine($"| {name} | " + string.Join(" | ", cells) + " |");
        }

        TestContext.Out.WriteLine(table.ToString());
        if (Environment.GetEnvironmentVariable("COMBAT_SIMULATION_OUTPUT") is { Length: > 0 } output)
        {
            await File.WriteAllTextAsync(output, table.ToString()).ConfigureAwait(false);
        }

        foreach (var (name, player, _) in players)
        {
            Assert.That(player.Attributes![Stats.SkillMultiplier], Is.LessThanOrEqualTo(5f), name);
            await player.DisposeAsync().ConfigureAwait(false);
        }
    }

    private static async ValueTask<double> AverageDamageAsync(Player attacker, IAttackable defender, SkillEntry skill, bool isCombo = false)
    {
        double total = 0;
        for (var i = 0; i < Hits; i++)
        {
            var hit = await attacker.CalculateDamageAsync(defender, skill, isCombo).ConfigureAwait(false);
            total += hit.HealthDamage + hit.ShieldDamage;
        }

        return total / Hits;
    }

    private async ValueTask<Monster?> SpawnMonsterAsync(MonsterDefinition definition)
    {
        // A spawn area of the monster on its map, where its points are valid; that of any other for the monsters of invasions.
        var spawns = this._configuration.Maps.SelectMany(m => m.MonsterSpawns).ToList();
        if ((spawns.FirstOrDefault(s => s.MonsterDefinition == definition) ?? spawns.First(s => s.MonsterDefinition?.Number == 275)) is not { GameMap: { } mapDefinition } spawn
            || await this._gameContext.GetMapAsync((ushort)mapDefinition.Number).ConfigureAwait(false) is not { } map)
        {
            return null;
        }

        var monster = new Monster(spawn, definition, map, NullDropGenerator.Instance, new NullMonsterIntelligence(), this._gameContext.PlugInManager, this._gameContext.PathFinderPool);
        monster.Initialize();
        return monster;
    }

    private async ValueTask<(string Name, Player Player, SkillEntry Skill)> CreatePlayerAsync(string name, byte classNumber, short skillNumber, byte weaponGroup, short wingNumber)
    {
        var (player, _) = PlayerTestHelper.CreateRemotePlayer(this._gameContext, new ClientVersion(6, 3, ClientLanguage.English));
        var characterClass = this._configuration.CharacterClasses.Single(c => c.Number == classNumber);
        var character = player.PersistenceContext.CreateNew<Character>();
        character.Name = name;
        player.PersistenceContext.InitializeNewCharacter(character, characterClass);
        foreach (var attribute in character.Attributes)
        {
            if (attribute.Definition == Stats.Level)
            {
                attribute.Value = Level;
            }
            else if (attribute.Definition == Stats.BaseStrength || attribute.Definition == Stats.BaseAgility
                     || attribute.Definition == Stats.BaseVitality || attribute.Definition == Stats.BaseEnergy
                     || attribute.Definition == Stats.BaseLeadership)
            {
                attribute.Value = Stat;
            }
        }

        bool Qualifies(ItemDefinition item) => item.QualifiedCharacters.Contains(characterClass);
        ItemDefinition? Strongest(byte group) => this._configuration.Items
            .Where(i => i.Group == group && Qualifies(i) && i.ItemSlot is not null && i.Width > 0)
            .OrderByDescending(i => i.DropLevel)
            .FirstOrDefault();

        var weapon = this._configuration.Items
            .Where(i => i.Group == weaponGroup && Qualifies(i) && i.ItemSlot is not null && i.Skill?.Number != 0 && i.Durability > 0
                        && i.BasePowerUpAttributes.Any(p => p.TargetAttribute == Stats.MaximumPhysBaseDmgByWeapon || p.TargetAttribute == Stats.StaffRise || p.TargetAttribute == Stats.ScepterRise || p.TargetAttribute == Stats.MaximumPhysBaseDmg))
            .OrderByDescending(i => i.DropLevel)
            .First();
        this.Equip(player, character, weapon, InventoryConstants.LeftHandSlot);
        if (weaponGroup == 4 && this._configuration.Items.FirstOrDefault(i => i.Group == 4 && i.Number == 15) is { } arrows)
        {
            this.Equip(player, character, arrows, InventoryConstants.RightHandSlot, 0);
        }

        foreach (var (group, slot) in new (byte, byte)[] { (7, InventoryConstants.HelmSlot), (8, InventoryConstants.ArmorSlot), (9, InventoryConstants.PantsSlot), (10, InventoryConstants.GlovesSlot), (11, InventoryConstants.BootsSlot) })
        {
            if (Strongest(group) is { } armor)
            {
                this.Equip(player, character, armor, slot);
            }
        }

        this.Equip(player, character, this._configuration.Items.First(i => i.Group == (wingNumber == 40 ? 12 : 12) && i.Number == wingNumber), InventoryConstants.WingsSlot);

        var skill = player.PersistenceContext.CreateNew<SkillEntry>();
        skill.Skill = this._configuration.Skills.First(s => s.Number == skillNumber);
        character.LearnedSkills.Add(skill);

        await PlayerTestHelper.EnterWorldAsync(player, character).ConfigureAwait(false);
        await this._gameContext.AddPlayerAsync(player).ConfigureAwait(false);
        player.Attributes![Stats.CurrentHealth] = player.Attributes[Stats.MaximumHealth];
        player.Attributes[Stats.CurrentShield] = player.Attributes[Stats.MaximumShield];
        return (name, player, player.SkillList!.GetSkill((ushort)skillNumber) ?? skill);
    }

    private void Equip(Player player, Character character, ItemDefinition definition, byte slot, byte level = 15)
    {
        var item = player.PersistenceContext.CreateNew<Item>();
        item.Definition = definition;
        item.ItemSlot = slot;
        item.Level = Math.Min(level, definition.MaximumItemLevel);
        item.Durability = definition.Durability;
        item.HasSkill = definition.Skill is not null;
        var options = definition.PossibleItemOptions.SelectMany(o => o.PossibleOptions).ToList();

        void Add(IncreasableItemOption option, int optionLevel)
        {
            var link = player.PersistenceContext.CreateNew<ItemOptionLink>();
            link.ItemOption = option;
            link.Level = optionLevel;
            item.ItemOptions.Add(link);
        }

        int Highest(IncreasableItemOption option) => option.LevelDependentOptions.Count > 0 ? option.LevelDependentOptions.Max(l => l.Level) : 0;

        foreach (var option in options.Where(o => o.OptionType == ItemOptionTypes.Excellent || o.OptionType == ItemOptionTypes.Wing || o.OptionType == ItemOptionTypes.Luck || o.OptionType == ItemOptionTypes.GuardianOption))
        {
            Add(option, Highest(option));
        }

        // The additional option of a wing is one of its kinds: the recovery of health, as the jewels of additional give it.
        var additional = options.Where(o => o.OptionType == ItemOptionTypes.Option).ToList();
        if ((additional.FirstOrDefault(o => o.PowerUpDefinition?.TargetAttribute == Stats.HealthRecoveryMultiplier && definition.Group == 12) ?? additional.FirstOrDefault()) is { } added)
        {
            Add(added, Highest(added));
        }

        // The jewel of harmony: the damage (physical maximum or wizardry) of a weapon, the defense of an armor.
        var harmony = options.Where(o => o.OptionType == ItemOptionTypes.HarmonyOption).ToList();
        if ((harmony.FirstOrDefault(o => o.LevelDependentOptions.Any(l => l.PowerUpDefinition?.TargetAttribute == Stats.WizardryBaseDmg || l.PowerUpDefinition?.TargetAttribute == Stats.MaximumPhysBaseDmg || l.PowerUpDefinition?.TargetAttribute == Stats.DefenseBase))
             ?? harmony.FirstOrDefault()) is { } harmonyOption)
        {
            Add(harmonyOption, Highest(harmonyOption));
        }

        character.Inventory!.Items.Add(item);
    }
}
