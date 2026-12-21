// <copyright file="UpdateSeason2NoShieldPotionsPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Updates;

using System.Runtime.InteropServices;
using MUnique.OpenMU.DataModel.Configuration.Items;
using MUnique.OpenMU.GameLogic.PlayerActions.ItemConsumeActions;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// Takes the potions of the shield (SD) out of a Season 2 database, as the servers of season 2 had only the potions of
/// health, mana and the antidote: the small, medium and large shield potions, the complex potions and the elite SD potion
/// don't drop from monsters anymore, the chaos machine doesn't mix them, the in-game shop doesn't sell them, and the ones
/// which players have do nothing when they're used.
/// </summary>
[PlugIn]
[Display(Name = nameof(MUnique.OpenMU.Persistence.Initialization.Properties.PlugInResources.UpdateSeason2NoShieldPotionsPlugIn_Name), Description = nameof(MUnique.OpenMU.Persistence.Initialization.Properties.PlugInResources.UpdateSeason2NoShieldPotionsPlugIn_Description), ResourceType = typeof(MUnique.OpenMU.Persistence.Initialization.Properties.PlugInResources))]
[Guid("6B1E3D85-4F27-4A9C-8D60-2E7C5B1A9F43")]
public class UpdateSeason2NoShieldPotionsPlugIn : UpdatePlugInBase
{
    /// <summary>
    /// The plug-in name.
    /// </summary>
    internal const string PlugInName = "Update Season 2: no shield potions";

    /// <summary>
    /// The plug-in description.
    /// </summary>
    internal const string PlugInDescription = "This update takes the potions of the shield (SD) out of the game: no drops, no chaos machine mixes, no in-game shop, and the ones which players have do nothing.";

    /// <summary>
    /// The item group of the potions.
    /// </summary>
    private const byte PotionGroup = 14;

    /// <summary>
    /// The numbers of the shield potions: the small, medium and large shield potions, the small, medium and large complex
    /// potions and the elite SD potion.
    /// </summary>
    private static readonly short[] ShieldPotionNumbers = [35, 36, 37, 38, 39, 40, 133];

    /// <summary>
    /// The consume handlers of the shield potions.
    /// </summary>
    private static readonly Type[] ShieldPotionHandlers =
    [
        typeof(SmallShieldPotionConsumeHandlerPlugIn),
        typeof(MediumShieldPotionConsumeHandlerPlugIn),
        typeof(LargeShieldPotionConsumeHandlerPlugIn),
        typeof(SmallComplexPotionConsumeHandlerPlugIn),
        typeof(MediumComplexPotionConsumeHandlerPlugIn),
        typeof(LargeComplexPotionConsumeHandlerPlugIn),
        typeof(EliteShieldPotionConsumeHandlerPlugIn),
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
    public override DateTime CreatedAt => new(2026, 12, 21, 18, 0, 0, DateTimeKind.Utc);

    /// <summary>
    /// Takes the shield potions out of the game.
    /// </summary>
    /// <param name="context">The persistence context.</param>
    /// <param name="gameConfiguration">The game configuration.</param>
    /// <returns>The task.</returns>
    internal static async ValueTask RemoveShieldPotionsAsync(IContext context, GameConfiguration gameConfiguration)
    {
        var potions = gameConfiguration.Items.Where(IsShieldPotion).ToList();
        foreach (var potion in potions)
        {
            potion.DropsFromMonsters = false;
        }

        foreach (var monster in gameConfiguration.Monsters)
        {
            foreach (var crafting in monster.ItemCraftings.Where(c => c.SimpleCraftingSettings?.ResultItems.Any(r => IsShieldPotion(r.ItemDefinition)) is true).ToList())
            {
                monster.ItemCraftings.Remove(crafting);
                await context.DeleteAsync(crafting).ConfigureAwait(false);
            }

            if (monster.MerchantStore is { } store)
            {
                foreach (var item in store.Items.Where(i => IsShieldPotion(i.Definition)).ToList())
                {
                    store.Items.Remove(item);
                    await context.DeleteAsync(item).ConfigureAwait(false);
                }
            }
        }

        foreach (var group in gameConfiguration.DropItemGroups)
        {
            foreach (var potion in group.PossibleItems.Where(IsShieldPotion).ToList())
            {
                group.PossibleItems.Remove(potion);
            }
        }

        if (gameConfiguration.CashShopConfiguration is { } cashShop)
        {
            foreach (var package in cashShop.Packages.Where(p => p.Products.Any(product => IsShieldPotion(product.ItemDefinition))))
            {
                package.IsForSale = false;
            }
        }

        foreach (var handler in ShieldPotionHandlers)
        {
            var configuration = gameConfiguration.PlugInConfigurations.FirstOrDefault(c => c.TypeId == handler.GUID);
            if (configuration is null)
            {
                configuration = context.CreateNew<PlugInConfiguration>();
                configuration.TypeId = handler.GUID;
                gameConfiguration.PlugInConfigurations.Add(configuration);
            }

            configuration.IsActive = false;
        }
    }

    /// <inheritdoc />
    protected override async ValueTask ApplyAsync(IContext context, GameConfiguration gameConfiguration)
    {
        await RemoveShieldPotionsAsync(context, gameConfiguration).ConfigureAwait(false);
    }

    private static bool IsShieldPotion(ItemDefinition? item)
        => item is { Group: PotionGroup } && ShieldPotionNumbers.Contains(item.Number);
}
