// <copyright file="AddSeason2WingTalismansPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Updates;

using System.Runtime.InteropServices;
using MUnique.OpenMU.DataModel.Configuration.ItemCrafting;
using MUnique.OpenMU.DataModel.Configuration.Items;
using MUnique.OpenMU.GameLogic.PlayerActions.Craftings;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// Adds the talismans of the wings to a Season 2 database (<see cref="WingTalismans"/>): put into the mix of the wings
/// of the first, second or third level of the chaos machine, the mix makes the wing of the talisman. The talismans of
/// season 6 (13/83 to 13/92, without those of the summoner) are joined by four of the third wings (13/200 to 13/203).
/// </summary>
[PlugIn]
[Display(Name = nameof(MUnique.OpenMU.Persistence.Initialization.Properties.PlugInResources.AddSeason2WingTalismansPlugIn_Name), Description = nameof(MUnique.OpenMU.Persistence.Initialization.Properties.PlugInResources.AddSeason2WingTalismansPlugIn_Description), ResourceType = typeof(MUnique.OpenMU.Persistence.Initialization.Properties.PlugInResources))]
[Guid("4C8E1A62-7D93-4B05-9E2F-1A6D3C8B5E79")]
public class AddSeason2WingTalismansPlugIn : UpdatePlugInBase
{
    /// <summary>
    /// The plug-in name.
    /// </summary>
    internal const string PlugInName = "Add Season 2 wing talismans";

    /// <summary>
    /// The plug-in description.
    /// </summary>
    internal const string PlugInDescription = "This update adds the talismans of the wings, which make the mixes of the wings of the first, second and third level make the wing of the talisman.";

    /// <summary>
    /// The number of the crafting of the wings of the first level.
    /// </summary>
    private const byte FirstWingsCrafting = 11;

    /// <summary>
    /// The number of the crafting of the wings of the second level.
    /// </summary>
    private const byte SecondWingsCrafting = 7;

    /// <summary>
    /// The number of the crafting of the wings of the third level (its second stage).
    /// </summary>
    private const byte ThirdWingsCrafting = 39;

    private static readonly Dictionary<short, string> Names = new()
    {
        { 83, "Talisman of Wings of Satan" },
        { 84, "Talisman of Wings of Heaven" },
        { 85, "Talisman of Wings of Elf" },
        { 87, "Talisman of Cape of Emperor" },
        { 88, "Talisman of Wings of Dragon" },
        { 89, "Talisman of Wings of Soul" },
        { 90, "Talisman of Wings of Spirits" },
        { 92, "Talisman of Wings of Darkness" },
        { 200, "Talisman of Wing of Storm" },
        { 201, "Talisman of Wing of Eternal" },
        { 202, "Talisman of Wing of Illusion" },
        { 203, "Talisman of Wing of Ruin" },
    };

    /// <inheritdoc />
    public override string Name => PlugInName;

    /// <inheritdoc />
    public override string Description => PlugInDescription;

    /// <inheritdoc />
    public override string DataInitializationKey => VersionSeason2.DataInitialization.Id;

    /// <inheritdoc />
    public override bool IsMandatory => true;

    /// <inheritdoc />
    public override DateTime CreatedAt => new(2026, 12, 22, 12, 0, 0, DateTimeKind.Utc);

    /// <summary>
    /// Adds the talismans and lets the mixes of the wings take them.
    /// </summary>
    /// <param name="context">The persistence context.</param>
    /// <param name="gameConfiguration">The game configuration.</param>
    internal static void AddTalismans(IContext context, GameConfiguration gameConfiguration)
    {
        var talismans = Names.ToDictionary(n => n.Key, n => GetOrCreateTalisman(context, gameConfiguration, n.Key, n.Value));
        var craftings = gameConfiguration.Monsters
            .Where(m => m.NpcWindow == NpcWindow.ChaosMachine)
            .SelectMany(m => m.ItemCraftings)
            .ToList();
        AddRequirement(context, craftings, FirstWingsCrafting, WingTalismans.FirstWings.Keys.Select(n => talismans[n]));
        AddRequirement(context, craftings, SecondWingsCrafting, WingTalismans.SecondWings.Keys.Select(n => talismans[n]));
        AddRequirement(context, craftings, ThirdWingsCrafting, WingTalismans.ThirdWings.Keys.Select(n => talismans[n]));
    }

    /// <inheritdoc />
    protected override ValueTask ApplyAsync(IContext context, GameConfiguration gameConfiguration)
    {
        AddTalismans(context, gameConfiguration);
        return ValueTask.CompletedTask;
    }

    private static ItemDefinition GetOrCreateTalisman(IContext context, GameConfiguration gameConfiguration, short number, string name)
    {
        if (gameConfiguration.Items.FirstOrDefault(i => i.Group == WingTalismans.TalismanGroup && i.Number == number) is { } existing)
        {
            return existing;
        }

        var item = context.CreateNew<ItemDefinition>();
        item.Group = WingTalismans.TalismanGroup;
        item.Number = number;
        item.Name = name;
        item.Width = 1;
        item.Height = 1;
        item.Durability = 1;
        item.Value = 100;
        item.DropsFromMonsters = false;
        item.SetGuid(item.Group, item.Number);
        gameConfiguration.Items.Add(item);
        return item;
    }

    private static void AddRequirement(IContext context, IEnumerable<ItemCrafting> craftings, byte craftingNumber, IEnumerable<ItemDefinition> talismans)
    {
        foreach (var settings in craftings.Where(c => c.Number == craftingNumber).Select(c => c.SimpleCraftingSettings).OfType<SimpleCraftingSettings>())
        {
            var list = talismans.ToList();
            if (settings.RequiredItems.Any(r => r.PossibleItems.Intersect(list).Any()))
            {
                continue;
            }

            // An optional ingredient: one talisman, which is used up by the mix, whether it succeeds or fails.
            var requirement = context.CreateNew<ItemCraftingRequiredItem>();
            foreach (var talisman in list)
            {
                requirement.PossibleItems.Add(talisman);
            }

            requirement.MinimumAmount = 0;
            requirement.MaximumAmount = 1;
            requirement.SuccessResult = MixResult.Disappear;
            requirement.FailResult = MixResult.Disappear;
            settings.RequiredItems.Add(requirement);
        }
    }
}
