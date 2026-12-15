// <copyright file="InitializationKeyTest.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Tests;

using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.Persistence.Initialization.Updates;
using MUnique.OpenMU.Persistence.InMemory;

/// <summary>
/// Tests <see cref="DataUpdateService.DetermineInitializationKeyAsync"/> for a database without a kept key, which it
/// guesses from the client definitions.
/// </summary>
[TestFixture]
internal class InitializationKeyTest
{
    /// <summary>
    /// Tests that the data of season 2, which has the clients of season 6 as well, is recognized by its own client,
    /// whichever client comes first.
    /// </summary>
    [Test]
    public async Task Season2IsRecognizedBesidesTheClientsOfSeason6Async()
    {
        var provider = CreateProvider((6, 3), (2, 0), (106, 3));

        using var context = provider.CreateNewContext();
        Assert.That(await DataUpdateService.DetermineInitializationKeyAsync(context).ConfigureAwait(false), Is.EqualTo(VersionSeason2.DataInitialization.Id));
    }

    /// <summary>
    /// Tests that the data of season 6 is still recognized by its client.
    /// </summary>
    [Test]
    public async Task Season6IsRecognizedAsync()
    {
        var provider = CreateProvider((6, 3));

        using var context = provider.CreateNewContext();
        Assert.That(await DataUpdateService.DetermineInitializationKeyAsync(context).ConfigureAwait(false), Is.EqualTo(VersionSeasonSix.DataInitialization.Id));
    }

    private static InMemoryPersistenceContextProvider CreateProvider(params (byte Season, byte Episode)[] clients)
    {
        var provider = new InMemoryPersistenceContextProvider();
        using var context = provider.CreateNewContext();
        foreach (var (season, episode) in clients)
        {
            var client = context.CreateNew<GameClientDefinition>();
            client.Season = season;
            client.Episode = episode;
        }

        return provider;
    }
}
