// <copyright file="CashShopClientScriptWriter.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Web.AdminPanel.Services;

using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Text;
using MUnique.OpenMU.DataModel;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.DataModel.Entities;
using MUnique.OpenMU.GameLogic.CashShop;
using MUnique.OpenMU.Web.AdminPanel.Properties;

/// <summary>
/// Writes the cash shop script of the game client (<c>IBSCategory.txt</c>, <c>IBSPackage.txt</c> and
/// <c>IBSProduct.txt</c>) from the catalog of the server, so that the client shows what the server sells.
/// </summary>
/// <remarks>
/// The client reads the script from <c>Data\InGameShopScript\[SaleZone].[Year].[YearId]\</c>, the version which the
/// server sends. Each coin which a package for sale uses becomes a sales zone; its categories are the
/// <see cref="CashShopSettings.ScriptCategories"/>, followed by one for the packages which are in no category.
/// The names are the translations of the package names in <see cref="CashShopSettings.ScriptLanguage"/>, the
/// descriptions the <see cref="CashShopSettings.ScriptDescriptions"/>. The files are UTF-8 with a byte order mark,
/// which the client recognizes, with one record per line and the fields separated by '@'.
/// The item field of packages and products (InGamePackageID) is the item code of the client, followed by
/// <c>+level</c> if the item has a level, e.g. <c>7179+8</c> for Box of Kundun +1. The original script has only the
/// code; clients which read the field as a number stop at the '+' and still get it, while the open source client
/// draws the picture of the item at its level.
/// The price options of a package are ordered by price, so the buy dialog lists them from the cheapest. Their products
/// are named after the package, followed by their quantity and duration if the package has several price options, e.g.
/// "Lucky Coin x10" or "Seal of Wealth (7 dias)", so the storage and the confirmations show which option was bought.
/// The products of packages which aren't for sale are written too, without their packages, so that the items of the
/// cash shop storage which were bought before keep their names.
/// </remarks>
public static class CashShopClientScriptWriter
{
    /// <summary>
    /// The file name of the categories.
    /// </summary>
    public const string CategoryFileName = "IBSCategory.txt";

    /// <summary>
    /// The file name of the packages.
    /// </summary>
    public const string PackageFileName = "IBSPackage.txt";

    /// <summary>
    /// The file name of the products.
    /// </summary>
    public const string ProductFileName = "IBSProduct.txt";

    // The values of the script's enumerations, which the client reads (or carries along) as they are.
    private const int NormalCategory = 200;
    private const int OpenCategory = 201;
    private const int PackageType = 170;
    private const int ForSale = 182;
    private const int NotForSale = 183;
    private const int Giftable = 184;
    private const int NotGiftable = 185;
    private const int NoCapsule = 177;
    private const int NotDeleted = 181;
    private const int CashTypeFlag = 669;
    private const int WCoinCCashType = 508;
    private const int WCoinPCashType = 509;
    private const int GoblinPointsCashType = 0;
    private const int PropertyType = 142;
    private const int MustProperty = 145;
    private const int ProductNotDeleted = 144;
    private const int StorageGroup = 673;
    private const int ShareFlag = 518;
    private const int ConsumableProduct = 138;
    private const int PeriodProduct = 135;
    private const int QuantityProperty = 7;
    private const int PeriodProperty = 2;
    private const int CountUnit = 680;
    private const int SecondsUnit = 386;
    private const string StartDate = "20260101000000";
    private const string EndDate = "20991231235959";

    /// <summary>
    /// The first sequence number of the categories; the sales zones are numbered from 1.
    /// </summary>
    private const int FirstCategorySequence = 100;

    /// <summary>
    /// The longest line in bytes which the client reads; it reads a line into a buffer of 1024 bytes.
    /// </summary>
    private const int MaximumLineBytes = 1023;

    private static readonly CashShopCoinType[] ZoneOrder = [CashShopCoinType.WCoinC, CashShopCoinType.WCoinP, CashShopCoinType.GoblinPoints];

    /// <summary>
    /// Gets the name of the script folder of the configured version, e.g. "512.2026.001".
    /// </summary>
    /// <param name="configuration">The cash shop configuration.</param>
    /// <returns>The folder name.</returns>
    public static string GetFolderName(CashShopConfiguration configuration)
    {
        return string.Create(CultureInfo.InvariantCulture, $"{configuration.ScriptSaleZone:000}.{configuration.ScriptYear:0000}.{configuration.ScriptYearId:000}");
    }

    /// <summary>
    /// Creates the contents of the three script files.
    /// </summary>
    /// <param name="configuration">The cash shop configuration.</param>
    /// <param name="settings">The settings with the categories, descriptions and language of the script.</param>
    /// <returns>The file contents by file name.</returns>
    public static IReadOnlyDictionary<string, byte[]> CreateFiles(CashShopConfiguration configuration, CashShopSettings settings)
    {
        var culture = GetCulture(settings.ScriptLanguage);
        var categories = new List<string>();
        var packages = new List<string>();
        var products = new List<string>();
        var writtenPriceSequences = new HashSet<(int ProductSequence, int PriceSequence)>();
        var forSale = configuration.Packages.Where(p => p.IsForSale && p.Products.Count > 0).OrderBy(p => p.PackageSequence).ToList();
        var descriptions = settings.ScriptDescriptions
            .GroupBy(d => d.PackageSequence)
            .ToDictionary(g => g.Key, g => g.First().Text);
        var zoneSequence = 0;
        var categorySequence = FirstCategorySequence;
        foreach (var coinType in ZoneOrder.Where(coin => forSale.Any(p => p.CoinType == coin)))
        {
            zoneSequence++;
            var coinName = typeof(Account).GetPropertyCaption(coinType.ToString(), culture);
            categories.Add(Line(zoneSequence, coinName, NormalCategory, OpenCategory, zoneSequence, zoneSequence, 1));
            var order = 0;
            foreach (var (name, members) in GetCategories(settings, forSale.Where(p => p.CoinType == coinType).ToList(), culture))
            {
                categorySequence++;
                order++;
                categories.Add(Line(categorySequence, name, NormalCategory, OpenCategory, zoneSequence, order, 0));
                var viewOrder = 0;
                foreach (var package in members)
                {
                    viewOrder++;
                    packages.Add(PackageLine(categorySequence, viewOrder, package, descriptions.GetValueOrDefault(package.PackageSequence, string.Empty), coinName, culture));
                    products.AddRange(OrderedProducts(package)
                        .Where(product => writtenPriceSequences.Add((product.ProductSequence, product.PriceSequence)))
                        .SelectMany(product => ProductLines(package, product, culture)));
                }
            }
        }

        foreach (var package in configuration.Packages.Where(p => !p.IsForSale).OrderBy(p => p.PackageSequence))
        {
            products.AddRange(OrderedProducts(package)
                .Where(product => writtenPriceSequences.Add((product.ProductSequence, product.PriceSequence)))
                .SelectMany(product => ProductLines(package, product, culture)));
        }

        return new Dictionary<string, byte[]>
        {
            [CategoryFileName] = Encode(categories),
            [PackageFileName] = Encode(packages),
            [ProductFileName] = Encode(products),
        };
    }

    /// <summary>
    /// Writes the script as a zip archive, with the files in the folder of the configured version.
    /// </summary>
    /// <param name="configuration">The cash shop configuration.</param>
    /// <param name="settings">The settings with the categories, descriptions and language of the script.</param>
    /// <param name="target">The target stream.</param>
    public static void WriteArchive(CashShopConfiguration configuration, CashShopSettings settings, Stream target)
    {
        var folder = GetFolderName(configuration);
        using var archive = new ZipArchive(target, ZipArchiveMode.Create, leaveOpen: true);
        foreach (var (fileName, content) in CreateFiles(configuration, settings))
        {
            var entry = archive.CreateEntry($"{folder}/{fileName}");
            using var entryStream = entry.Open();
            entryStream.Write(content);
        }
    }

    private static CultureInfo GetCulture(string? name)
    {
        try
        {
            return string.IsNullOrWhiteSpace(name) ? CultureInfo.InvariantCulture : CultureInfo.GetCultureInfo(name);
        }
        catch (CultureNotFoundException)
        {
            return CultureInfo.InvariantCulture;
        }
    }

    private static IEnumerable<(string Name, IReadOnlyList<CashShopPackage> Packages)> GetCategories(CashShopSettings settings, IReadOnlyList<CashShopPackage> packages, CultureInfo culture)
    {
        var bySequence = packages.GroupBy(p => p.PackageSequence).ToDictionary(g => g.Key, g => g.First());
        var listed = new HashSet<int>();
        foreach (var category in settings.ScriptCategories)
        {
            var members = category.PackageSequences
                .Where(sequence => bySequence.ContainsKey(sequence))
                .Distinct()
                .Select(sequence => bySequence[sequence])
                .ToList();
            listed.UnionWith(members.Select(p => p.PackageSequence));
            if (members.Count > 0)
            {
                yield return (category.Name, members);
            }
        }

        var others = packages.Where(p => !listed.Contains(p.PackageSequence)).ToList();
        if (others.Count > 0)
        {
            yield return (Resources.ResourceManager.GetString(nameof(Resources.CashShopScriptOtherCategory), culture) ?? Resources.CashShopScriptOtherCategory, others);
        }
    }

    private static string PackageLine(int categorySequence, int viewOrder, CashShopPackage package, string description, string coinName, CultureInfo culture)
    {
        var products = OrderedProducts(package).ToList();
        var productSequences = string.Concat(products.Select(p => p.ProductSequence).Distinct().Select(sequence => $"{sequence}|"));
        var priceSequences = package.IsBundle ? string.Empty : string.Concat(products.Select(p => $"{p.PriceSequence}|"));
        var price = package.IsBundle ? package.Price : products.Min(p => p.Price);
        var (cashSequence, mileageFlag, cashType) = package.CoinType switch
        {
            CashShopCoinType.WCoinP => (3, 0, WCoinPCashType),
            CashShopCoinType.GoblinPoints => (5, 1, GoblinPointsCashType),
            _ => (2, 0, WCoinCCashType),
        };

        object[] head =
        [
            categorySequence, viewOrder, package.PackageSequence, GetName(package, culture), PackageType, price,
        ];
        object[] tail =
        [
            string.Empty, package.IsForSale ? ForSale : NotForSale, package.IsGiftable ? Giftable : NotGiftable, StartDate, EndDate,
            NoCapsule, 1, coinName, coinName, NotDeleted, NormalCategory, 0, productSequences, ScriptItem(products[0]),
            cashSequence, package.IsBundle ? 1 : products.Count, priceSequences, mileageFlag, cashType, CashTypeFlag,
        ];

        // The description is the only free text which can be long; it's shortened to fit into the line of the client.
        var fixedBytes = Encoding.UTF8.GetByteCount(Line([.. head, string.Empty, .. tail]));
        var text = Truncate(Sanitize(description, true), MaximumLineBytes - fixedBytes);
        return Line([.. head, text, .. tail]);
    }

    private static IEnumerable<string> ProductLines(CashShopPackage package, CashShopProduct product, CultureInfo culture)
    {
        var name = package.IsBundle && product.ItemDefinition is { } item
            ? Sanitize(item.Name.GetTranslation(culture) ?? string.Empty, false)
            : GetOptionName(package, product, culture);
        var unit = Resources.ResourceManager.GetString(nameof(Resources.CashShopScriptQuantityUnit), culture) ?? Resources.CashShopScriptQuantityUnit;
        var itemCode = ScriptItem(product);
        yield return Line(product.ProductSequence, name, "Quantity", product.Quantity, unit, product.Price, product.PriceSequence, PropertyType, MustProperty, 1, ProductNotDeleted, StorageGroup, ShareFlag, itemCode, QuantityProperty, ConsumableProduct, CountUnit);
        if (product.Duration > TimeSpan.Zero)
        {
            yield return Line(product.ProductSequence, name, "Duration", (long)product.Duration.TotalSeconds, "s", product.Price, product.PriceSequence, PropertyType, MustProperty, 2, ProductNotDeleted, StorageGroup, ShareFlag, itemCode, PeriodProperty, PeriodProduct, SecondsUnit);
        }
    }

    /// <summary>
    /// Gets the price options of a package in the order of the script: by price, then by price sequence.
    /// </summary>
    private static IEnumerable<CashShopProduct> OrderedProducts(CashShopPackage package)
    {
        return package.Products.OrderBy(p => p.Price).ThenBy(p => p.PriceSequence);
    }

    /// <summary>
    /// Gets the name of a price option: the name of the package, followed by the quantity and the duration of the
    /// product if the package has several price options, e.g. "Lucky Coin x10" or "Seal of Wealth (7 dias)". The
    /// quantity is left out when it's 1 and the product has a duration.
    /// </summary>
    private static string GetOptionName(CashShopPackage package, CashShopProduct product, CultureInfo culture)
    {
        var name = GetName(package, culture);
        if (package.Products.Count < 2)
        {
            return name;
        }

        if (product.Quantity > 1 || product.Duration <= TimeSpan.Zero)
        {
            name += string.Create(CultureInfo.InvariantCulture, $" x{product.Quantity}");
        }

        if (product.Duration > TimeSpan.Zero)
        {
            name += $" ({FormatDuration(product.Duration, culture)})";
        }

        return name;
    }

    /// <summary>
    /// Formats a duration in whole days, hours or minutes, e.g. "7 dias".
    /// </summary>
    private static string FormatDuration(TimeSpan duration, CultureInfo culture)
    {
        string Text(string resourceName, string fallback) => Resources.ResourceManager.GetString(resourceName, culture) ?? fallback;

        if (duration == TimeSpan.FromDays(1))
        {
            return Text(nameof(Resources.CashShopScriptOneDay), Resources.CashShopScriptOneDay);
        }

        var (format, value) = duration.Ticks switch
        {
            var ticks when ticks % TimeSpan.TicksPerDay == 0 => (Text(nameof(Resources.CashShopScriptDays), Resources.CashShopScriptDays), duration.TotalDays),
            var ticks when ticks % TimeSpan.TicksPerHour == 0 => (Text(nameof(Resources.CashShopScriptHours), Resources.CashShopScriptHours), duration.TotalHours),
            _ => (Text(nameof(Resources.CashShopScriptMinutes), Resources.CashShopScriptMinutes), Math.Ceiling(duration.TotalMinutes)),
        };
        return string.Format(culture, format, (long)value);
    }

    private static string GetName(CashShopPackage package, CultureInfo culture)
    {
        var name = package.Name.GetTranslation(culture);
        return Sanitize(string.IsNullOrWhiteSpace(name) ? package.PackageSequence.ToString(CultureInfo.InvariantCulture) : name, false);
    }

    /// <summary>
    /// Gets the item field of the script: the item code of the client, group * 512 + number, followed by
    /// <c>+level</c> if the product creates the item with a level.
    /// </summary>
    private static string ScriptItem(CashShopProduct product)
    {
        if (product.ItemDefinition is not { } item)
        {
            return "0";
        }

        var code = (item.Group * 512) + item.Number;
        return product.ItemLevel > 0
            ? string.Create(CultureInfo.InvariantCulture, $"{code}+{product.ItemLevel}")
            : code.ToString(CultureInfo.InvariantCulture);
    }

    /// <summary>
    /// Removes the separators of the script from a text. Line breaks of a description become '#', the line break of
    /// the client.
    /// </summary>
    private static string Sanitize(string text, bool keepLineBreaks)
    {
        var lineBreak = keepLineBreaks ? "#" : " ";
        return text.Replace("\r\n", lineBreak, StringComparison.Ordinal)
            .Replace('\r', '\n')
            .Replace("\n", lineBreak, StringComparison.Ordinal)
            .Replace('@', ' ')
            .Replace('|', ' ')
            .Trim();
    }

    private static string Truncate(string text, int maximumBytes)
    {
        if (Encoding.UTF8.GetByteCount(text) <= maximumBytes)
        {
            return text;
        }

        var length = text.Length;
        while (length > 0 && Encoding.UTF8.GetByteCount(text.AsSpan(0, length)) > Math.Max(maximumBytes, 0))
        {
            length--;
        }

        if (length > 0 && char.IsHighSurrogate(text[length - 1]))
        {
            length--;
        }

        return text[..length];
    }

    private static string Line(params object[] fields)
    {
        return string.Join('@', fields.Select(field => Convert.ToString(field, CultureInfo.InvariantCulture)));
    }

    private static byte[] Encode(IEnumerable<string> lines)
    {
        var text = string.Join("\r\n", lines);
        return [.. Encoding.UTF8.GetPreamble(), .. Encoding.UTF8.GetBytes(text)];
    }
}
