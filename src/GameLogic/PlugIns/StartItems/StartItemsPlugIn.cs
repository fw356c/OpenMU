// <copyright file="StartItemsPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlugIns.StartItems;

using System.Runtime.InteropServices;
using Microsoft.Extensions.Logging;
using MUnique.OpenMU.DataModel.Configuration.Items;
using MUnique.OpenMU.DataModel.Entities;
using MUnique.OpenMU.Persistence;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// Puts the start items of its class into the inventory of a new character, e.g. a set with excellent options for 7 days.
/// </summary>
[PlugIn]
[Display(Name = nameof(PlugInResources.StartItemsPlugIn_Name), Description = nameof(PlugInResources.StartItemsPlugIn_Description), ResourceType = typeof(PlugInResources))]
[Guid("C1E5A7D3-2B94-4F06-8E1A-5D3B7C9F2A64")]
public class StartItemsPlugIn : ICharacterCreatedPlugIn, ISupportCustomConfiguration<StartItemsConfiguration>, ISupportDefaultCustomConfiguration, IDisabledByDefault
{
    private static readonly byte FirstInventorySlot = InventoryConstants.EquippableSlotsCount;

    /// <inheritdoc />
    public StartItemsConfiguration? Configuration { get; set; }

    /// <inheritdoc />
    public object CreateDefaultConfig() => new StartItemsConfiguration();

    /// <inheritdoc />
    public void CharacterCreated(Account account, Character createdCharacter, IContext persistenceContext, GameConfiguration gameConfiguration, ILogger logger)
    {
        if (createdCharacter.Inventory is not { } inventory || createdCharacter.CharacterClass is not { } characterClass)
        {
            return;
        }

        var occupied = new bool[InventoryConstants.InventoryRows, InventoryConstants.RowSize];
        foreach (var existing in inventory.Items)
        {
            Occupy(occupied, existing.ItemSlot, existing.Definition);
        }

        foreach (var entry in (this.Configuration ?? new StartItemsConfiguration()).Items.Where(e => e.CharacterClassNumber is null || e.CharacterClassNumber == characterClass.Number))
        {
            if (gameConfiguration.Items.FirstOrDefault(d => d.Group == entry.ItemGroup && d.Number == entry.ItemNumber && d.IsActive) is not { } definition)
            {
                continue;
            }

            if (FindFreeSlot(occupied, definition) is not { } slot)
            {
                logger.LogWarning("No free inventory slot for the start item {item} of {character}.", definition.Name, createdCharacter.Name);
                break;
            }

            var item = persistenceContext.CreateNew<Item>();
            item.Definition = definition;
            item.ItemSlot = slot;
            item.Level = Math.Min(entry.Level, definition.MaximumItemLevel);
            item.Durability = definition.Durability;
            item.HasSkill = entry.Skill && definition.Skill is not null;
            if (entry.DurationDays > 0)
            {
                item.ExpiresAt = DateTime.UtcNow.AddDays(entry.DurationDays);
            }

            AddOptions(item, entry, persistenceContext);
            inventory.Items.Add(item);
            Occupy(occupied, slot, definition);
        }
    }

    private static void AddOptions(Item item, StartItem entry, IContext persistenceContext)
    {
        var definitions = item.Definition!.PossibleItemOptions;
        if (entry.Luck && definitions.SelectMany(d => d.PossibleOptions).FirstOrDefault(o => o.OptionType == ItemOptionTypes.Luck) is { } luck)
        {
            var link = persistenceContext.CreateNew<ItemOptionLink>();
            link.ItemOption = luck;
            item.ItemOptions.Add(link);
        }

        if (entry.OptionLevel > 0 && definitions.SelectMany(d => d.PossibleOptions).FirstOrDefault(o => o.OptionType == ItemOptionTypes.Option) is { } option)
        {
            var link = persistenceContext.CreateNew<ItemOptionLink>();
            link.ItemOption = option;
            link.Level = option.LevelDependentOptions.Count > 0 ? Math.Min(entry.OptionLevel, option.LevelDependentOptions.Max(o => o.Level)) : entry.OptionLevel;
            item.ItemOptions.Add(link);
        }

        // Bit n of the excellent options is the excellent option with the number n + 1, as the client shows them.
        var excellentOptions = definitions.SelectMany(d => d.PossibleOptions).Where(o => o.OptionType == ItemOptionTypes.Excellent);
        foreach (var excellent in excellentOptions.Where(o => o.Number is >= 1 and <= 8 && (entry.ExcellentOptions & (1 << (o.Number - 1))) != 0))
        {
            var link = persistenceContext.CreateNew<ItemOptionLink>();
            link.ItemOption = excellent;
            item.ItemOptions.Add(link);
            item.HasSkill |= item.Definition.Skill is not null;
        }
    }

    private static byte? FindFreeSlot(bool[,] occupied, ItemDefinition definition)
    {
        for (var row = 0; row <= occupied.GetLength(0) - definition.Height; row++)
        {
            for (var column = 0; column <= occupied.GetLength(1) - definition.Width; column++)
            {
                var free = true;
                for (var y = row; free && y < row + definition.Height; y++)
                {
                    for (var x = column; free && x < column + definition.Width; x++)
                    {
                        free = !occupied[y, x];
                    }
                }

                if (free)
                {
                    return (byte)(FirstInventorySlot + (row * occupied.GetLength(1)) + column);
                }
            }
        }

        return null;
    }

    private static void Occupy(bool[,] occupied, byte slot, ItemDefinition? definition)
    {
        if (slot < FirstInventorySlot || definition is null)
        {
            return;
        }

        var index = slot - FirstInventorySlot;
        var row = index / occupied.GetLength(1);
        var column = index % occupied.GetLength(1);
        for (var y = row; y < row + definition.Height && y < occupied.GetLength(0); y++)
        {
            for (var x = column; x < column + definition.Width && x < occupied.GetLength(1); x++)
            {
                occupied[y, x] = true;
            }
        }
    }
}
