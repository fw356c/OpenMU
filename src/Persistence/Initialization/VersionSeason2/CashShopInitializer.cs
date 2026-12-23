// <copyright file="CashShopInitializer.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.VersionSeason2;

using System.Globalization;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.GameLogic.CashShop;
using MUnique.OpenMU.Interfaces;
using MUnique.OpenMU.Persistence.Initialization.Properties;
using MUnique.OpenMU.Persistence.Initialization.Updates;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// Initializes the cash shop of Season 2: VIP passes, lucky coins for the roulette, seals and the boxes of Kundun,
/// all for WCoin (C).
/// </summary>
/// <remarks>
/// The packages match the client script 512.2026.001 of the Season 2 client
/// (<c>Data\InGameShopScript\512.2026.001</c>), which the admin panel exports from this catalog and the
/// <see cref="CashShopSettings"/> (categories and descriptions, in Portuguese). The client sends the sequence numbers
/// of the script, so changes of the catalog are only shown after the script was exported and shipped with the client.
/// The VIP pass (the client's 30-Day Pass, 14/126) is delivered by the <see cref="VipDeliveryPlugIn"/>; its quantity
/// is the number of VIP days. The seals are delivered into the inventory, and their effect lasts 30 minutes.
/// </remarks>
internal sealed class CashShopInitializer : InitializerBase
{
    /// <summary>
    /// The sales zone of the script version.
    /// </summary>
    internal const short ScriptSaleZone = 512;

    /// <summary>
    /// The year of the script version.
    /// </summary>
    internal const short ScriptYear = 2026;

    /// <summary>
    /// The id within the year of the script version.
    /// </summary>
    internal const short ScriptYearId = 1;

    /// <summary>
    /// The language of the exported client script.
    /// </summary>
    internal const string ScriptLanguage = "pt-BR";

    // The banner which comes with the game client.
    private const short BannerSaleZone = 583;

    private const short BannerYear = 2011;

    private const short BannerYearId = 1;

    private const byte BoxOfKundunGroup = 14;

    private const short BoxOfKundunNumber = 11;

    /// <summary>
    /// The item level of the Box of Kundun +1; +2 to +5 follow.
    /// </summary>
    private const byte BoxOfKundunFirstLevel = 8;

    private static readonly CultureInfo ScriptCulture = CultureInfo.GetCultureInfo(ScriptLanguage);

    /// <summary>
    /// Initializes a new instance of the <see cref="CashShopInitializer"/> class.
    /// </summary>
    /// <param name="context">The context.</param>
    /// <param name="gameConfiguration">The game configuration.</param>
    public CashShopInitializer(IContext context, GameConfiguration gameConfiguration)
        : base(context, gameConfiguration)
    {
    }

    /// <summary>
    /// Gets the packages of the catalog, with the sequence numbers of the client script.
    /// </summary>
    private static IReadOnlyList<PackageDefinition> Packages { get; } =
    [
        new(1, 1, () => CashShopSeason2Texts.PackageVip7, () => CashShopSeason2Texts.CategoryVip, () => CashShopSeason2Texts.DescriptionVip7, 14, 126, 0, [new(1, 300, 7)]),
        new(2, 2, () => CashShopSeason2Texts.PackageVip30, () => CashShopSeason2Texts.CategoryVip, () => CashShopSeason2Texts.DescriptionVip30, 14, 126, 0, [new(2, 1000, 30)]),
        new(3, 3, () => CashShopSeason2Texts.PackageLuckyCoin, () => CashShopSeason2Texts.CategoryRoulette, () => CashShopSeason2Texts.DescriptionLuckyCoin, 14, 100, 0, [new(3, 10, 1), new(4, 90, 10), new(5, 400, 50)]),
        new(4, 4, () => CashShopSeason2Texts.PackageSealOfAscension, () => CashShopSeason2Texts.CategorySeals, () => CashShopSeason2Texts.DescriptionSealOfAscension, 13, 43, 0, [new(6, 50, 1)]),
        new(5, 5, () => CashShopSeason2Texts.PackageSealOfWealth, () => CashShopSeason2Texts.CategorySeals, () => CashShopSeason2Texts.DescriptionSealOfWealth, 13, 44, 0, [new(7, 80, 1)]),
        new(6, 6, () => CashShopSeason2Texts.PackageSealOfHealing, () => CashShopSeason2Texts.CategorySeals, () => CashShopSeason2Texts.DescriptionSealOfHealing, 13, 62, 0, [new(8, 60, 1)]),
        new(7, 7, () => CashShopSeason2Texts.PackageSealOfDivinity, () => CashShopSeason2Texts.CategorySeals, () => CashShopSeason2Texts.DescriptionSealOfDivinity, 13, 63, 0, [new(9, 60, 1)]),
        new(8, 8, () => CashShopSeason2Texts.PackageSealOfSustenance, () => CashShopSeason2Texts.CategorySeals, () => CashShopSeason2Texts.DescriptionSealOfSustenance, 13, 45, 0, [new(10, 30, 1)]),
        new(9, 9, () => CashShopSeason2Texts.PackageBoxOfKundun1, () => CashShopSeason2Texts.CategoryKundun, () => CashShopSeason2Texts.DescriptionBoxOfKundun, BoxOfKundunGroup, BoxOfKundunNumber, BoxOfKundunFirstLevel, [new(11, 100, 1)]),
        new(10, 10, () => CashShopSeason2Texts.PackageBoxOfKundun2, () => CashShopSeason2Texts.CategoryKundun, () => CashShopSeason2Texts.DescriptionBoxOfKundun, BoxOfKundunGroup, BoxOfKundunNumber, BoxOfKundunFirstLevel + 1, [new(12, 200, 1)]),
        new(11, 11, () => CashShopSeason2Texts.PackageBoxOfKundun3, () => CashShopSeason2Texts.CategoryKundun, () => CashShopSeason2Texts.DescriptionBoxOfKundun, BoxOfKundunGroup, BoxOfKundunNumber, BoxOfKundunFirstLevel + 2, [new(13, 400, 1)]),
        new(12, 12, () => CashShopSeason2Texts.PackageBoxOfKundun4, () => CashShopSeason2Texts.CategoryKundun, () => CashShopSeason2Texts.DescriptionBoxOfKundun, BoxOfKundunGroup, BoxOfKundunNumber, BoxOfKundunFirstLevel + 3, [new(14, 600, 1)]),
        new(13, 13, () => CashShopSeason2Texts.PackageBoxOfKundun5, () => CashShopSeason2Texts.CategoryKundun, () => CashShopSeason2Texts.DescriptionBoxOfKundun, BoxOfKundunGroup, BoxOfKundunNumber, BoxOfKundunFirstLevel + 4, [new(15, 800, 1)]),
    ];

    /// <inheritdoc />
    public override void Initialize()
    {
        this.CreateVipPass();
        if (this.GameConfiguration.CashShopConfiguration is not null)
        {
            return;
        }

        var configuration = this.Context.CreateNew<CashShopConfiguration>();
        configuration.ScriptSaleZone = ScriptSaleZone;
        configuration.ScriptYear = ScriptYear;
        configuration.ScriptYearId = ScriptYearId;
        configuration.BannerSaleZone = BannerSaleZone;
        configuration.BannerYear = BannerYear;
        configuration.BannerYearId = BannerYearId;
        this.GameConfiguration.CashShopConfiguration = configuration;

        foreach (var definition in Packages)
        {
            var package = this.Context.CreateNew<CashShopPackage>();
            package.PackageSequence = definition.Sequence;
            package.Name = LocalizedString.FromResource(definition.Name);
            package.CoinType = CashShopCoinType.WCoinC;
            package.IsForSale = true;
            package.IsGiftable = true;
            configuration.Packages.Add(package);
            foreach (var option in definition.Options)
            {
                var product = this.Context.CreateNew<CashShopProduct>();
                product.ProductSequence = definition.ProductSequence;
                product.PriceSequence = option.PriceSequence;
                product.Price = option.Price;
                product.Quantity = option.Quantity;
                product.ItemDefinition = this.GameConfiguration.Items.FirstOrDefault(item => item.Group == definition.ItemGroup && item.Number == definition.ItemNumber);
                product.ItemLevel = definition.ItemLevel;
                package.Products.Add(product);
            }
        }
    }

    /// <summary>
    /// Determines whether the configuration uses the script of this catalog.
    /// </summary>
    /// <param name="configuration">The cash shop configuration.</param>
    /// <returns><c>true</c>, if the configuration uses the script of this catalog.</returns>
    internal static bool UsesSeason2Script(CashShopConfiguration configuration)
    {
        return configuration.ScriptSaleZone == ScriptSaleZone
               && configuration.ScriptYear == ScriptYear
               && configuration.ScriptYearId == ScriptYearId;
    }

    /// <summary>
    /// Activates the cash shop and the delivery of the VIP pass, and sets the categories and descriptions of the
    /// exported client script. The other settings of the cash shop stay as they are.
    /// </summary>
    /// <param name="context">The context.</param>
    /// <param name="gameConfiguration">The game configuration.</param>
    internal static void ApplySettings(IContext context, GameConfiguration gameConfiguration)
    {
        GetOrCreatePlugInConfiguration(context, gameConfiguration, typeof(VipDeliveryPlugIn)).IsActive = true;
        var plugInConfiguration = GetOrCreatePlugInConfiguration(context, gameConfiguration, typeof(CashShopFeaturePlugIn));
        plugInConfiguration.IsActive = true;
        var settings = plugInConfiguration.GetConfiguration<CashShopSettings>(PlainConfigurationReferenceHandler.Instance) ?? new CashShopSettings();
        settings.ScriptLanguage = ScriptLanguage;
        settings.ScriptCategories = Packages.GroupBy(p => Text(p.Category))
            .Select(group => new CashShopScriptCategory { Name = group.Key, PackageSequences = group.Select(p => p.Sequence).ToList() })
            .ToList();
        settings.ScriptDescriptions = Packages
            .Select(p => new CashShopScriptDescription { PackageSequence = p.Sequence, Text = Text(p.Description) })
            .ToList();
        plugInConfiguration.SetConfiguration(settings, PlainConfigurationReferenceHandler.Instance);
    }

    private static string Text(System.Linq.Expressions.Expression<Func<string>> resource)
    {
        var name = ((System.Linq.Expressions.MemberExpression)resource.Body).Member.Name;
        return CashShopSeason2Texts.ResourceManager.GetString(name, ScriptCulture) ?? string.Empty;
    }

    private static PlugInConfiguration GetOrCreatePlugInConfiguration(IContext context, GameConfiguration gameConfiguration, Type plugInType)
    {
        if (gameConfiguration.PlugInConfigurations.FirstOrDefault(c => c.TypeId == plugInType.GUID) is { } existing)
        {
            return existing;
        }

        var configuration = context.CreateNew<PlugInConfiguration>();
        configuration.SetGuid(plugInType.GUID);
        configuration.TypeId = plugInType.GUID;
        gameConfiguration.PlugInConfigurations.Add(configuration);
        return configuration;
    }

    private void CreateVipPass()
    {
        var pass = VipDeliveryPlugIn.VipPass;
        if (this.GameConfiguration.Items.Any(item => item.Group == pass.Group && item.Number == pass.Number))
        {
            return;
        }

        // Like the other items of the delivery plugins, it has no item rules, because it never reaches the inventory.
        var item = this.Context.CreateNew<DataModel.Configuration.Items.ItemDefinition>();
        item.Group = pass.Group;
        item.Number = pass.Number!.Value;
        item.Name = LocalizedString.FromResource(() => CashShopSeason2Texts.VipPass);
        item.Width = 1;
        item.Height = 1;
        item.Durability = 1;
        item.SetGuid(item.Group, item.Number);
        this.GameConfiguration.Items.Add(item);
    }

    /// <summary>
    /// A package of the catalog, whose price options share one product sequence.
    /// </summary>
    private sealed record PackageDefinition(
        int Sequence,
        int ProductSequence,
        System.Linq.Expressions.Expression<Func<string>> Name,
        System.Linq.Expressions.Expression<Func<string>> Category,
        System.Linq.Expressions.Expression<Func<string>> Description,
        byte ItemGroup,
        short ItemNumber,
        byte ItemLevel,
        PriceOption[] Options);

    /// <summary>
    /// A price option of a package.
    /// </summary>
    private sealed record PriceOption(int PriceSequence, int Price, int Quantity);
}
