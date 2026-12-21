// <copyright file="AddSeason2CustomJewelsPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Updates;

using System.Runtime.InteropServices;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.DataModel.Configuration.Items;
using MUnique.OpenMU.GameLogic.PlayerActions.ItemConsumeActions.CustomJewels;
using MUnique.OpenMU.GameLogic.Roulette;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// Adds the custom jewels to a Season 2 database: the items (group 14, numbers 180 to 187) of the jewels of level,
/// skill, luck, additional, excellent, ancient, full and wing, which the consume handlers in
/// <see cref="CustomJewelConsumeHandlerPlugInBase"/> apply to items, and their prizes of the roulette. Items and
/// prizes which exist already stay as they are.
/// </summary>
[PlugIn]
[Display(Name = nameof(MUnique.OpenMU.Persistence.Initialization.Properties.PlugInResources.AddSeason2CustomJewelsPlugIn_Name), Description = nameof(MUnique.OpenMU.Persistence.Initialization.Properties.PlugInResources.AddSeason2CustomJewelsPlugIn_Description), ResourceType = typeof(MUnique.OpenMU.Persistence.Initialization.Properties.PlugInResources))]
[Guid("7F2C9A41-B6D3-4E58-8A17-3C5E0D9B2F64")]
public class AddSeason2CustomJewelsPlugIn : UpdatePlugInBase
{
    /// <summary>
    /// The plug-in name.
    /// </summary>
    internal const string PlugInName = "Add Season 2 custom jewels";

    /// <summary>
    /// The plug-in description.
    /// </summary>
    internal const string PlugInDescription = "This update adds the jewels of level, skill, luck, additional, excellent, ancient and full and their prizes of the roulette.";

    /// <summary>
    /// The names of the custom jewels, by their item number.
    /// </summary>
    private static readonly string[] JewelNames =
    [
        "Jewel of Level",
        "Jewel of Skill",
        "Jewel of Luck",
        "Jewel of Additional",
        "Jewel of Excellent",
        "Jewel of Ancient",
        "Jewel of Full",
        "Jewel of Wing",
    ];

    /// <inheritdoc />
    public override string Name => PlugInName;

    /// <inheritdoc />
    public override string Description => PlugInDescription;

    /// <inheritdoc />
    public override string DataInitializationKey => VersionSeason2.DataInitialization.Id;

    /// <inheritdoc />
    public override bool IsMandatory => true;

    /// <inheritdoc />
    public override DateTime CreatedAt => new(2026, 12, 19, 12, 0, 0, DateTimeKind.Utc);

    /// <summary>
    /// Adds the items of the custom jewels which don't exist yet.
    /// </summary>
    /// <param name="context">The persistence context.</param>
    /// <param name="gameConfiguration">The game configuration.</param>
    internal static void AddJewelItems(IContext context, GameConfiguration gameConfiguration)
    {
        for (var index = 0; index < JewelNames.Length; index++)
        {
            var number = (short)(CustomJewelConsumeHandlerPlugInBase.FirstItemNumber + index);
            if (gameConfiguration.Items.Any(i => i.Group == CustomJewelConsumeHandlerPlugInBase.ItemGroup && i.Number == number))
            {
                continue;
            }

            var item = context.CreateNew<ItemDefinition>();
            item.Name = JewelNames[index];
            item.Group = CustomJewelConsumeHandlerPlugInBase.ItemGroup;
            item.Number = number;
            item.DropsFromMonsters = false;
            item.DropLevel = 0;
            item.Durability = 1;
            item.Width = 1;
            item.Height = 1;
            item.Value = 20;
            item.SetGuid(item.Group, item.Number);
            gameConfiguration.Items.Add(item);
        }
    }

    /// <summary>
    /// Adds the prizes of the custom jewels to the roulette, which don't exist yet.
    /// </summary>
    /// <param name="gameConfiguration">The game configuration.</param>
    internal static void AddRoulettePrizes(GameConfiguration gameConfiguration)
    {
        AddRoulettePrizes(gameConfiguration, RouletteConfiguration.CreateCustomJewelPrizes());
    }

    /// <summary>
    /// Adds the prizes to the stored configuration of the roulette, which has none of their items yet.
    /// </summary>
    /// <param name="gameConfiguration">The game configuration.</param>
    /// <param name="prizes">The prizes.</param>
    internal static void AddRoulettePrizes(GameConfiguration gameConfiguration, IEnumerable<RoulettePrize> prizes)
    {
        var plugInConfiguration = gameConfiguration.PlugInConfigurations.FirstOrDefault(c => c.TypeId == typeof(RouletteFeaturePlugIn).GUID);
        // The configuration is stored with reference metadata ($id, $values), like every plugin configuration.
        if (plugInConfiguration?.GetConfiguration<RouletteConfiguration>(PlainConfigurationReferenceHandler.Instance) is not { } configuration)
        {
            // Without a stored configuration, the roulette uses its default prizes, which contain these prizes.
            return;
        }

        var added = false;
        foreach (var prize in prizes)
        {
            if (configuration.Prizes.Any(p => p.ItemGroup == prize.ItemGroup && p.ItemNumber == prize.ItemNumber))
            {
                continue;
            }

            configuration.Prizes.Add(prize);
            added = true;
        }

        if (added)
        {
            plugInConfiguration.SetConfiguration(configuration, PlainConfigurationReferenceHandler.Instance);
        }
    }

    /// <inheritdoc />
    protected override ValueTask ApplyAsync(IContext context, GameConfiguration gameConfiguration)
    {
        AddJewelItems(context, gameConfiguration);
        AddRoulettePrizes(gameConfiguration);
        return ValueTask.CompletedTask;
    }
}
