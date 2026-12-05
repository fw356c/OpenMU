// <copyright file="ItemSerializer7BytesTests.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Tests;

using Microsoft.Extensions.Logging.Abstractions;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.DataModel.Configuration.Items;
using MUnique.OpenMU.DataModel.Entities;
using MUnique.OpenMU.GameServer.RemoteView;
using MUnique.OpenMU.Persistence;
using MUnique.OpenMU.Persistence.Initialization.VersionSeasonSix;
using MUnique.OpenMU.Persistence.InMemory;

/// <summary>
/// Tests for the <see cref="ItemSerializer7Bytes"/>.
/// </summary>
[TestFixture]
public class ItemSerializer7BytesTests
{
    private GameConfiguration _gameConfiguration = null!;
    private IPersistenceContextProvider _contextProvider = null!;

    /// <summary>
    /// Sets up the configuration data.
    /// </summary>
    [OneTimeSetUp]
    public async ValueTask SetupAsync()
    {
        this._contextProvider = new InMemoryPersistenceContextProvider();
        await new DataInitialization(this._contextProvider, new NullLoggerFactory()).CreateInitialDataAsync(1, false).ConfigureAwait(false);
        this._gameConfiguration = (await this._contextProvider.CreateNewConfigurationContext().GetAsync<GameConfiguration>().ConfigureAwait(false)).First();
    }

    /// <summary>
    /// Tests that the 7 bytes are the first 7 bytes of the 12-byte format.
    /// </summary>
    [Test]
    public void BytesAreTheFirstSevenOfTheExtendedFormat()
    {
        using var context = this._contextProvider.CreateNewContext(this._gameConfiguration);
        var item = this.CreateBlade(context);

        var sevenBytes = new byte[7];
        var written = new ItemSerializer7Bytes().SerializeItem(sevenBytes, item);
        var twelveBytes = new byte[12];
        new ItemSerializer().SerializeItem(twelveBytes, item);

        Assert.That(written, Is.EqualTo(7));
        Assert.That(sevenBytes, Is.EqualTo(twelveBytes.Take(7).ToArray()));
    }

    /// <summary>
    /// Tests that an item survives the serialization and deserialization.
    /// </summary>
    [Test]
    public void RoundTrip()
    {
        using var context = this._contextProvider.CreateNewContext(this._gameConfiguration);
        var item = this.CreateBlade(context);
        var serializer = new ItemSerializer7Bytes();
        var bytes = new byte[serializer.NeededSpace];
        serializer.SerializeItem(bytes, item);

        var deserialized = serializer.DeserializeItem(bytes, this._gameConfiguration, context);

        Assert.Multiple(() =>
        {
            Assert.That(deserialized.Definition, Is.EqualTo(item.Definition));
            Assert.That(deserialized.Level, Is.EqualTo(item.Level));
            Assert.That(deserialized.Durability, Is.EqualTo(item.Durability));
            Assert.That(deserialized.HasSkill, Is.EqualTo(item.HasSkill));
            Assert.That(deserialized.ItemOptions.Count, Is.EqualTo(item.ItemOptions.Count));
        });
    }

    private Item CreateBlade(IContext context)
    {
        var item = context.CreateNew<Item>();
        item.Definition = this._gameConfiguration.Items.First(i => i.Name.ValueInNeutralLanguage == "Blade");
        item.Level = 9;
        item.Durability = 23;
        item.HasSkill = true;
        var luck = context.CreateNew<ItemOptionLink>();
        luck.ItemOption = item.Definition.PossibleItemOptions.SelectMany(def => def.PossibleOptions.Where(p => p.OptionType == ItemOptionTypes.Luck)).First();
        item.ItemOptions.Add(luck);
        var option = context.CreateNew<ItemOptionLink>();
        option.ItemOption = item.Definition.PossibleItemOptions.SelectMany(def => def.PossibleOptions.Where(p => p.OptionType == ItemOptionTypes.Option)).First();
        option.Level = 2;
        item.ItemOptions.Add(option);
        return item;
    }
}
