// <copyright file="Season2QuestItemDropsTest.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Tests;

using Microsoft.Extensions.Logging.Abstractions;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.Persistence.Initialization.Updates;
using MUnique.OpenMU.Persistence.InMemory;

/// <summary>
/// Tests for the drop chances of the quest items of season 2, see <see cref="UpdateSeason2QuestItemDropsPlugIn"/>.
/// </summary>
[TestFixture]
internal class Season2QuestItemDropsTest
{
    private const short LastRaisedQuestNumber = 3;

    /// <summary>
    /// Tests that the class quests up to the "Dark Stone" have the raised chance in a new database, while the quest of
    /// the third class keeps its higher chances.
    /// </summary>
    [Test]
    public async Task NewDatabaseHasRaisedChancesAsync()
    {
        var (context, gameConfiguration) = await CreateConfigurationAsync().ConfigureAwait(false);
        using var _ = context;

        AssertChances(gameConfiguration);
    }

    /// <summary>
    /// Tests that the update raises the chances of an existing database, but keeps a changed one, and that applying it
    /// twice changes nothing.
    /// </summary>
    [Test]
    public async Task UpdateRaisesUnchangedChancesAsync()
    {
        var (context, gameConfiguration) = await CreateConfigurationAsync().ConfigureAwait(false);
        using var _ = context;
        var groups = GetDropGroups(gameConfiguration, number => number <= LastRaisedQuestNumber);
        groups.ForEach(group => group.Chance = 10.0 / 10000.0);
        var changed = groups[0];
        changed.Chance = 0.05;

        var update = new UpdateSeason2QuestItemDropsPlugIn();
        await update.ApplyUpdateAsync(context, gameConfiguration).ConfigureAwait(false);
        await update.ApplyUpdateAsync(context, gameConfiguration).ConfigureAwait(false);

        Assert.That(changed.Chance, Is.EqualTo(0.05));
        changed.Chance = UpdateSeason2QuestItemDropsPlugIn.DropChance;
        AssertChances(gameConfiguration);
    }

    private static void AssertChances(GameConfiguration gameConfiguration)
    {
        var raised = GetDropGroups(gameConfiguration, number => number <= LastRaisedQuestNumber);
        var others = GetDropGroups(gameConfiguration, number => number > LastRaisedQuestNumber);
        Assert.Multiple(() =>
        {
            Assert.That(raised, Has.Count.EqualTo(13));
            Assert.That(raised.Select(group => group.Chance), Is.All.EqualTo(UpdateSeason2QuestItemDropsPlugIn.DropChance));
            Assert.That(others.Select(group => group.Chance).Distinct(), Is.EquivalentTo(new[] { 0.03, 0.04, 0.05 }));
        });
    }

    private static List<DropItemGroup> GetDropGroups(GameConfiguration gameConfiguration, Func<short, bool> isQuestIncluded)
        => gameConfiguration.Monsters
            .SelectMany(monster => monster.Quests)
            .Where(quest => isQuestIncluded(quest.Number))
            .SelectMany(quest => quest.RequiredItems)
            .Select(requirement => requirement.DropItemGroup)
            .OfType<DropItemGroup>()
            .ToList();

    private static async Task<(IContext Context, GameConfiguration GameConfiguration)> CreateConfigurationAsync()
    {
        var contextProvider = new InMemoryPersistenceContextProvider();
        await new VersionSeason2.DataInitialization(contextProvider, new NullLoggerFactory()).CreateInitialDataAsync(1, false).ConfigureAwait(false);
        var context = contextProvider.CreateNewConfigurationContext();
        return (context, (await context.GetAsync<GameConfiguration>().ConfigureAwait(false)).First());
    }
}
