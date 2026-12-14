// <copyright file="GemstoneRefineryCrafting.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlayerActions.Craftings;

using MUnique.OpenMU.DataModel.Configuration.ItemCrafting;
using MUnique.OpenMU.GameLogic.Attributes;
using MUnique.OpenMU.GameLogic.PlayerActions.Items;
using MUnique.OpenMU.GameLogic.Views.NPC;

/// <summary>
/// The refinery of gemstones into jewels of harmony, which refines any number of gemstones at once: the
/// success rate of the crafting applies to each gemstone, so that e.g. 20 gemstones give 16 jewels on average.
/// </summary>
public class GemstoneRefineryCrafting : SimpleItemCraftingHandler
{
    private readonly SimpleCraftingSettings _settings;

    /// <summary>
    /// Initializes a new instance of the <see cref="GemstoneRefineryCrafting"/> class.
    /// </summary>
    /// <param name="settings">The settings.</param>
    public GemstoneRefineryCrafting(SimpleCraftingSettings settings)
        : base(settings)
    {
        this._settings = settings;
    }

    /// <inheritdoc />
    public override CraftingResult? TryGetRequiredItems(Player player, out IList<CraftingRequiredItemLink> items, out byte successRateByItems)
    {
        var result = base.TryGetRequiredItems(player, out items, out successRateByItems);
        if (result is null)
        {
            // The success rate applies to each gemstone when the jewels are created.
            successRateByItems = 100;
        }

        return result;
    }

    /// <inheritdoc />
    protected override async ValueTask<List<Item>> CreateOrModifyResultItemsAsync(IList<CraftingRequiredItemLink> requiredItems, Player player, byte socketSlot, byte successRate)
    {
        var gemstoneCount = requiredItems.Sum(link => link.Items.Count());
        var rate = ApplyCraftingBonus((byte)Math.Clamp((int)this._settings.SuccessPercent, 0, 100), player.Attributes?[Stats.CraftingBonusPercentage] ?? 0);
        var resultDefinition = this._settings.ResultItems.FirstOrDefault()?.ItemDefinition;
        var createdItems = new List<Item>();
        if (resultDefinition is null)
        {
            return createdItems;
        }

        for (var i = 0; i < gemstoneCount; i++)
        {
            if (!Rand.NextRandomBool(rate))
            {
                continue;
            }

            var jewel = player.PersistenceContext.CreateNew<Item>();
            jewel.Definition = resultDefinition;
            jewel.Durability = 1;
            if (!await player.TemporaryStorage!.AddItemAsync(jewel).ConfigureAwait(false))
            {
                await player.PersistenceContext.DeleteAsync(jewel).ConfigureAwait(false);
                break;
            }

            createdItems.Add(jewel);
        }

        await player.ShowLocalizedBlueMessageAsync(nameof(PlayerMessage.GemstoneRefineryResult), createdItems.Count, gemstoneCount).ConfigureAwait(false);
        return createdItems;
    }
}
