// <copyright file="CashShopClientScriptWriterTests.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Web.Tests.Pages;

using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Text;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.GameLogic.CashShop;
using MUnique.OpenMU.Interfaces;
using MUnique.OpenMU.PlugIns;
using MUnique.OpenMU.Web.AdminPanel.Services;
using BasicModel = MUnique.OpenMU.Persistence.BasicModel;

/// <summary>
/// Tests for the <see cref="CashShopClientScriptWriter"/>, which exports the cash shop script of the game client.
/// </summary>
[TestFixture]
public class CashShopClientScriptWriterTests
{
    private BasicModel.CashShopConfiguration _configuration = null!;

    private CashShopSettings _settings = null!;

    /// <summary>
    /// Sets up a catalog with a VIP pass, a coin with three price options, a package for Goblin Points which is in no
    /// category, a time-limited ticket and a package which isn't for sale.
    /// </summary>
    [SetUp]
    public void Setup()
    {
        this._configuration = new BasicModel.CashShopConfiguration { ScriptSaleZone = 512, ScriptYear = 2026, ScriptYearId = 1 };
        var pass = new BasicModel.ItemDefinition { Group = 14, Number = 126, Name = "VIP Pass" };
        var coin = new BasicModel.ItemDefinition { Group = 14, Number = 100, Name = "Lucky Coin" };
        var ticket = new BasicModel.ItemDefinition { Group = 13, Number = 124, Name = "Ticket" };
        this._configuration.Packages.Add(CreatePackage(1, new LocalizedString("VIP (7 days)").WithTranslation(CultureInfo.GetCultureInfo("pt"), "VIP (7 dias)"), CashShopCoinType.WCoinC, (1, 1, 300, pass, 7, TimeSpan.Zero)));
        this._configuration.Packages.Add(CreatePackage(3, "Lucky Coin", CashShopCoinType.WCoinC, (3, 3, 10, coin, 1, TimeSpan.Zero), (3, 4, 90, coin, 10, TimeSpan.Zero), (3, 5, 400, coin, 50, TimeSpan.Zero)));
        this._configuration.Packages.Add(CreatePackage(4, "Ticket", CashShopCoinType.WCoinC, (4, 6, 50, ticket, 1, TimeSpan.FromDays(1))));
        this._configuration.Packages.Add(CreatePackage(5, "Coin for points", CashShopCoinType.GoblinPoints, (5, 7, 20, coin, 1, TimeSpan.Zero)));
        var notForSale = CreatePackage(6, "Not for sale", CashShopCoinType.WCoinC, (6, 8, 1, coin, 1, TimeSpan.Zero));
        notForSale.IsForSale = false;
        this._configuration.Packages.Add(notForSale);
        this._settings = new CashShopSettings
        {
            ScriptLanguage = "pt-BR",
            ScriptCategories =
            {
                new CashShopScriptCategory { Name = "VIP", PackageSequences = { 1 } },
                new CashShopScriptCategory { Name = "Roleta", PackageSequences = { 3, 99 } },
                new CashShopScriptCategory { Name = "Tudo", PackageSequences = { 3, 1, 4 } },
            },
            ScriptDescriptions = { new CashShopScriptDescription { PackageSequence = 1, Text = "VIP por 7 dias.\n+30% de experiência@" } },
        };
    }

    /// <summary>
    /// Tests the folder name of the script version.
    /// </summary>
    [Test]
    public void FolderNameIsTheScriptVersion()
    {
        Assert.That(CashShopClientScriptWriter.GetFolderName(this._configuration), Is.EqualTo("512.2026.001"));
    }

    /// <summary>
    /// Tests that each coin becomes a sales zone with its categories, followed by one for the packages which are in no
    /// category, and that empty categories are left out.
    /// </summary>
    [Test]
    public void CategoriesAreUnderTheZonesOfTheirCoins()
    {
        var lines = this.ReadLines(CashShopClientScriptWriter.CategoryFileName);
        Assert.That(lines, Is.EqualTo(new[]
        {
            "1@WCoin (C)@200@201@1@1@1",
            "101@VIP@200@201@1@1@0",
            "102@Roleta@200@201@1@2@0",
            "103@Tudo@200@201@1@3@0",
            "2@Goblin Points@200@201@2@2@1",
            "104@Outros@200@201@2@1@0",
        }));
    }

    /// <summary>
    /// Tests the package lines: one per category of the package, in the order of the category, with the translated name,
    /// the description with the client's line breaks, the price options and the cash type of the coin.
    /// </summary>
    [Test]
    public void PackagesAreListedInTheirCategories()
    {
        var lines = this.ReadLines(CashShopClientScriptWriter.PackageFileName);
        Assert.That(lines.Select(l => string.Join('@', l.Split('@').Take(3))), Is.EqualTo(new[] { "101@1@1", "102@1@3", "103@1@3", "103@2@1", "103@3@4", "104@1@5" }));
        var vip = lines[0].Split('@');
        Assert.That(vip, Has.Length.EqualTo(27));
        Assert.That(vip[3], Is.EqualTo("VIP (7 dias)"));
        Assert.That(vip[5], Is.EqualTo("300"));
        Assert.That(vip[6], Is.EqualTo("VIP por 7 dias.#+30% de experiência"));
        Assert.That(vip[8], Is.EqualTo("182"));
        Assert.That(vip[19], Is.EqualTo("1|"));
        Assert.That(vip[20], Is.EqualTo((14 * 512 + 126).ToString(CultureInfo.InvariantCulture)));
        Assert.That(vip[23], Is.EqualTo("1|"));
        Assert.That(vip[25], Is.EqualTo("508"));
        var coin = lines[1].Split('@');
        Assert.That(coin[22], Is.EqualTo("3"), "price count");
        Assert.That(coin[23], Is.EqualTo("3|4|5|"));
        Assert.That(lines[5].Split('@')[25], Is.EqualTo("0"), "Goblin Points");
    }

    /// <summary>
    /// Tests the product lines: a quantity for each price option, written once even if the package is in several
    /// categories, the period in seconds of a time-limited product, and the product of the package which isn't for
    /// sale, without its package, so that its items in the storage keep their name.
    /// </summary>
    [Test]
    public void ProductsHaveQuantityAndPeriod()
    {
        var lines = this.ReadLines(CashShopClientScriptWriter.ProductFileName);
        Assert.That(lines, Has.Length.EqualTo(8));
        Assert.That(lines[0], Is.EqualTo("1@VIP (7 dias)@Quantity@7@un.@300@1@142@145@1@144@673@518@7294@7@138@680"));
        Assert.That(lines.Count(l => l.StartsWith("3@", StringComparison.Ordinal)), Is.EqualTo(3));
        Assert.That(lines, Does.Contain("4@Ticket@Duration@86400@s@50@6@142@145@2@144@673@518@6780@2@135@386"));
        Assert.That(lines[^1], Does.StartWith("6@Not for sale@Quantity@1@"));
        Assert.That(this.ReadLines(CashShopClientScriptWriter.PackageFileName).Select(l => l.Split('@')[2]), Does.Not.Contain("6"));
    }

    /// <summary>
    /// Tests that the products of a package with several price options are named after their quantity and duration,
    /// so that the player sees which option he buys, and that the options are ordered by price.
    /// </summary>
    [Test]
    public void PriceOptionsAreNamedAfterTheirQuantityAndDurationAndOrderedByPrice()
    {
        var seal = new BasicModel.ItemDefinition { Group = 13, Number = 44, Name = "Seal of Wealth" };
        this._configuration.Packages.Add(CreatePackage(7, "Seal of Wealth", CashShopCoinType.WCoinC, (7, 21, 150, seal, 1, TimeSpan.FromDays(7)), (7, 9, 30, seal, 1, TimeSpan.FromDays(1)), (7, 22, 40, seal, 2, TimeSpan.FromHours(12))));

        var products = this.ReadLines(CashShopClientScriptWriter.ProductFileName).Select(l => l.Split('@')).ToList();
        var package = this.ReadLines(CashShopClientScriptWriter.PackageFileName).Select(l => l.Split('@')).Single(l => l[2] == "7");
        Assert.Multiple(() =>
        {
            Assert.That(products.Where(p => p[0] == "3").Select(p => p[1]), Is.EqualTo(new[] { "Lucky Coin x1", "Lucky Coin x10", "Lucky Coin x50" }));
            Assert.That(products.Where(p => p[0] == "7").Select(p => p[1]).Distinct(), Is.EqualTo(new[] { "Seal of Wealth (1 dia)", "Seal of Wealth x2 (12 h)", "Seal of Wealth (7 dias)" }));
            Assert.That(package[23], Is.EqualTo("9|22|21|"), "ordered by price");
            Assert.That(package[5], Is.EqualTo("30"), "the lowest price");
            Assert.That(products.Single(p => p[0] == "1")[1], Is.EqualTo("VIP (7 dias)"), "A single price option keeps the name of the package.");
        });
    }

    /// <summary>
    /// Tests that the item field of package and product carries the level of the item after a '+', so that the client
    /// draws the item at its level, while a reader of the number alone still gets the item code.
    /// </summary>
    [Test]
    public void ItemLevelFollowsTheItemCode()
    {
        var box = new BasicModel.ItemDefinition { Group = 14, Number = 11, Name = "Box of Luck" };
        var package = CreatePackage(7, "Box of Kundun +1", CashShopCoinType.WCoinC, (9, 11, 100, box, 1, TimeSpan.Zero));
        package.Products.Single().ItemLevel = 8;
        this._configuration.Packages.Add(package);

        var packageLine = this.ReadLines(CashShopClientScriptWriter.PackageFileName).Single(l => l.Split('@')[2] == "7");
        Assert.That(packageLine.Split('@')[20], Is.EqualTo("7179+8"));
        Assert.That(this.ReadLines(CashShopClientScriptWriter.ProductFileName), Does.Contain("9@Box of Kundun +1@Quantity@1@un.@100@11@142@145@1@144@673@518@7179+8@7@138@680"));
    }

    /// <summary>
    /// Tests that the files are UTF-8 with a byte order mark, which the client recognizes, and that the archive has
    /// them in the folder of the script version.
    /// </summary>
    [Test]
    public void ArchiveHasTheFilesInTheVersionFolder()
    {
        using var stream = new MemoryStream();
        CashShopClientScriptWriter.WriteArchive(this._configuration, this._settings, stream);
        stream.Position = 0;
        using var archive = new ZipArchive(stream, ZipArchiveMode.Read);
        Assert.That(archive.Entries.Select(e => e.FullName), Is.EquivalentTo(new[] { "512.2026.001/IBSCategory.txt", "512.2026.001/IBSPackage.txt", "512.2026.001/IBSProduct.txt" }));
        using var entry = archive.Entries[0].Open();
        var start = new byte[3];
        entry.ReadExactly(start);
        Assert.That(start, Is.EqualTo(Encoding.UTF8.GetPreamble()));
    }

    /// <summary>
    /// Tests that a long description is shortened, so that the line fits into the client's buffer of 1024 bytes.
    /// </summary>
    [Test]
    public void LongDescriptionFitsIntoTheLineOfTheClient()
    {
        this._settings.ScriptDescriptions[0].Text = new string('é', 2000);
        var line = this.ReadLines(CashShopClientScriptWriter.PackageFileName)[0];
        Assert.That(Encoding.UTF8.GetByteCount(line), Is.LessThanOrEqualTo(1023));
        Assert.That(line.Split('@'), Has.Length.EqualTo(27));
    }

    /// <summary>
    /// Tests the export of the Season 2 catalog, as the update of a Season 2 database creates it: the zone of WCoin (C)
    /// with the categories VIP, Roleta, Selos and Kundun, the Portuguese names and descriptions, the price options of
    /// the VIP pass and the seals, and the item codes.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task Season2CatalogIsExportedInPortugueseAsync()
    {
        var (configuration, settings) = await CreateSeason2CatalogAsync().ConfigureAwait(false);
        var files = CashShopClientScriptWriter.CreateFiles(configuration, settings);
        string[] Lines(string fileName) => Encoding.UTF8.GetString(files[fileName]).TrimStart('\uFEFF').Split("\r\n");

        Assert.That(CashShopClientScriptWriter.GetFolderName(configuration), Is.EqualTo("512.2026.001"));
        Assert.That(Lines(CashShopClientScriptWriter.CategoryFileName), Is.EqualTo(new[]
        {
            "1@WCoin (C)@200@201@1@1@1",
            "101@VIP@200@201@1@1@0",
            "102@Roleta@200@201@1@2@0",
            "103@Selos@200@201@1@3@0",
            "104@Kundun@200@201@1@4@0",
        }));
        var packages = Lines(CashShopClientScriptWriter.PackageFileName).Select(l => l.Split('@')).ToList();
        Assert.That(packages.Select(p => p[2]), Is.EqualTo(new[] { 1, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13 }.Select(i => i.ToString(CultureInfo.InvariantCulture))));
        Assert.That(packages[0][3], Is.EqualTo("VIP"));
        Assert.That(packages[0][6], Does.StartWith("VIP na conta:#"));
        Assert.That(packages[0][23], Is.EqualTo("16|1|17|18|"), "VIP: 3, 7, 30 and 90 days");
        Assert.That(packages[1][23], Is.EqualTo("3|4|5|"), "Lucky coins: 1, 10 and 50");
        Assert.That(packages.Skip(2).Take(5).Select(p => p[23]), Is.EqualTo(new[] { "6|19|20|", "7|21|22|", "8|23|24|", "9|25|26|", "10|27|28|" }), "Seals: 1, 7 and 30 days");
        Assert.That(packages[11][3], Is.EqualTo("Box of Kundun +5"));
        Assert.That(packages.Skip(7).Select(p => p[20]), Is.EqualTo(new[] { "7179+8", "7179+9", "7179+10", "7179+11", "7179+12" }), "Box of Kundun +1 to +5 is Box of Luck +8 to +12");
        Assert.That(packages[0][20], Is.EqualTo((14 * 512 + 126).ToString(CultureInfo.InvariantCulture)), "no level, no suffix");
        var products = Lines(CashShopClientScriptWriter.ProductFileName);
        Assert.That(products, Has.Length.EqualTo(48));
        Assert.That(products, Does.Contain("3@Lucky Coin x10@Quantity@10@un.@90@4@142@145@1@144@673@518@7268@7@138@680"));
        Assert.That(products, Does.Contain("5@Seal of Wealth (7 dias)@Duration@604800@s@150@21@142@145@2@144@673@518@6700@2@135@386"));
        Assert.That(products, Does.Contain("1@VIP (90 dias)@Duration@7776000@s@2500@18@142@145@2@144@673@518@7294@2@135@386"));
        Assert.That(products[^1], Does.StartWith("2@VIP (30 dias)@Duration@2592000@"), "The VIP pass of the first catalog, for the storages.");
    }

    /// <summary>
    /// Tests that the export of the Season 2 catalog is the script which the client ships in
    /// <c>Data\InGameShopScript\512.2026.001</c>, of which this test has a copy: when the catalog changes, the script of
    /// the client is exported again and both copies are replaced. The line breaks don't count.
    /// </summary>
    /// <param name="fileName">The name of the file.</param>
    /// <returns>The task.</returns>
    [TestCase(CashShopClientScriptWriter.CategoryFileName)]
    [TestCase(CashShopClientScriptWriter.PackageFileName)]
    [TestCase(CashShopClientScriptWriter.ProductFileName)]
    public async Task Season2CatalogIsTheShippedScriptAsync(string fileName)
    {
        var (configuration, settings) = await CreateSeason2CatalogAsync().ConfigureAwait(false);
        var files = CashShopClientScriptWriter.CreateFiles(configuration, settings);
        var shipped = await File.ReadAllBytesAsync(Path.Combine(TestContext.CurrentContext.TestDirectory, "Pages", "Season2ClientScript", fileName)).ConfigureAwait(false);

        // Git may store the files with other line breaks than the export; the client reads both.
        static string Text(byte[] content) => Encoding.UTF8.GetString(content).ReplaceLineEndings("\n");
        Assert.That(Text(files[fileName]), Is.EqualTo(Text(shipped)));
    }

    /// <summary>
    /// Creates the catalog and the settings of Season 2 with the update of a Season 2 database, in a configuration
    /// which has just the items of the catalog.
    /// </summary>
    /// <returns>The catalog and the settings.</returns>
    internal static async Task<(CashShopConfiguration Configuration, CashShopSettings Settings)> CreateSeason2CatalogAsync()
    {
        var contextProvider = new MUnique.OpenMU.Persistence.InMemory.InMemoryPersistenceContextProvider();
        using var context = contextProvider.CreateNewContext();
        var gameConfiguration = context.CreateNew<GameConfiguration>();
        foreach (var (group, number) in new (byte, short)[] { (14, 100), (13, 43), (13, 44), (13, 45), (13, 62), (13, 63), (14, 11) })
        {
            var item = context.CreateNew<MUnique.OpenMU.DataModel.Configuration.Items.ItemDefinition>();
            item.Group = group;
            item.Number = number;
            gameConfiguration.Items.Add(item);
        }

        await new MUnique.OpenMU.Persistence.Initialization.Updates.AddSeason2CashShopPlugIn().ApplyUpdateAsync(context, gameConfiguration).ConfigureAwait(false);
        var settings = gameConfiguration.PlugInConfigurations.Single(c => c.TypeId == typeof(CashShopFeaturePlugIn).GUID)
            .GetConfiguration<CashShopSettings>(MUnique.OpenMU.Persistence.Initialization.Updates.PlainConfigurationReferenceHandler.Instance)!;
        return (gameConfiguration.CashShopConfiguration!, settings);
    }

    private static BasicModel.CashShopPackage CreatePackage(int sequence, LocalizedString name, CashShopCoinType coinType, params (int ProductSequence, int PriceSequence, int Price, BasicModel.ItemDefinition Item, int Quantity, TimeSpan Duration)[] options)
    {
        var package = new BasicModel.CashShopPackage { PackageSequence = sequence, Name = name, CoinType = coinType, IsForSale = true, IsGiftable = true };
        foreach (var option in options)
        {
            package.Products.Add(new BasicModel.CashShopProduct
            {
                ProductSequence = option.ProductSequence,
                PriceSequence = option.PriceSequence,
                Price = option.Price,
                ItemDefinition = option.Item,
                Quantity = option.Quantity,
                Duration = option.Duration,
            });
        }

        return package;
    }

    private string[] ReadLines(string fileName)
    {
        var bytes = CashShopClientScriptWriter.CreateFiles(this._configuration, this._settings)[fileName];
        return Encoding.UTF8.GetString(bytes).TrimStart('\uFEFF').Split("\r\n");
    }
}
