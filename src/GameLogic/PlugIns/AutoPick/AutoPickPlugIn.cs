// <copyright file="AutoPickPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlugIns.AutoPick;

using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using MUnique.OpenMU.GameLogic.PlayerActions.Items;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// Picks up the drops of the categories which the players turned on with /pick, once per second, within a range.
/// It doesn't pick up in the safe zone, during a trade or with an open store, and only drops which the player may take.
/// </summary>
[PlugIn]
[Display(Name = nameof(PlugInResources.AutoPickPlugIn_Name), Description = nameof(PlugInResources.AutoPickPlugIn_Description), ResourceType = typeof(PlugInResources))]
[Guid("4D7A2E9B-1C58-4F36-A0B7-9E2C5D8F1A43")]
public class AutoPickPlugIn : IPeriodicTaskPlugIn, ISupportCustomConfiguration<AutoPickConfiguration>, ISupportDefaultCustomConfiguration, IDisabledByDefault
{
    private static readonly ConditionalWeakTable<Player, HashSet<string>> ActiveCategories = new();

    private static readonly PickupItemAction PickupAction = new();

    /// <inheritdoc />
    public AutoPickConfiguration? Configuration { get; set; }

    /// <summary>
    /// Gets the names of the categories which the player turned on.
    /// </summary>
    /// <param name="player">The player.</param>
    /// <returns>The names of the active categories.</returns>
    public static HashSet<string> GetActiveCategories(Player player) => ActiveCategories.GetValue(player, _ => new HashSet<string>(StringComparer.OrdinalIgnoreCase));

    /// <inheritdoc />
    public object CreateDefaultConfig() => new AutoPickConfiguration();

    /// <inheritdoc />
    public void ForceStart()
    {
        // Runs every second anyway.
    }

    /// <inheritdoc />
    public async ValueTask ExecuteTaskAsync(GameContext gameContext)
    {
        var configuration = this.Configuration ??= new AutoPickConfiguration();
        foreach (var player in await gameContext.GetPlayersAsync().ConfigureAwait(false))
        {
            if (!ActiveCategories.TryGetValue(player, out var active) || active.Count == 0)
            {
                continue;
            }

            try
            {
                await this.PickUpAsync(player, active, configuration).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                player.Logger.LogError(ex, "Automatic pick up failed for {player}.", player);
            }
        }
    }

    private static bool Matches(AutoPickCategory category, ILocateable drop) => (category.Kind, drop) switch
    {
        (AutoPickKind.Money, DroppedMoney) => true,
        (AutoPickKind.Item, DroppedItem { Item.Definition: { } definition }) => definition.Group == category.ItemGroup && definition.Number == category.ItemNumber,
        (AutoPickKind.Excellent, DroppedItem { Item: { } item }) => item.IsExcellent(),
        (AutoPickKind.Ancient, DroppedItem { Item: { } item }) => item.IsAncient(),
        _ => false,
    };

    private async ValueTask PickUpAsync(Player player, HashSet<string> active, AutoPickConfiguration configuration)
    {
        if (!player.IsAlive
            || player.CurrentMap is not { } map
            || configuration.DisabledMaps.Contains((short)map.MapId)
            || player.IsAtSafezone()
            || player.ShopStorage?.StoreOpen is true
            || player.PlayerState.CurrentState != PlayerState.EnteredWorld)
        {
            return;
        }

        var categories = configuration.Categories.Where(c => active.Contains(c.Name)).ToList();
        var picked = 0;
        foreach (var drop in map.GetDropsInRange(player.Position, configuration.Range).OrderBy(d => player.GetDistanceTo(d)))
        {
            if (picked >= configuration.MaximumPerSecond)
            {
                break;
            }

            if (drop is DroppedItem droppedItem && !droppedItem.IsPlayerAnOwner(player))
            {
                continue;
            }

            if (categories.Any(c => Matches(c, drop))
                && await PickupAction.TryAutoPickupAsync(player, drop, configuration.Range).ConfigureAwait(false))
            {
                picked++;
            }
        }
    }
}
