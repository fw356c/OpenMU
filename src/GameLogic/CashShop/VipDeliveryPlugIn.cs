// <copyright file="VipDeliveryPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.CashShop;

using System.Runtime.InteropServices;
using MUnique.OpenMU.GameLogic.Attributes;
using MUnique.OpenMU.GameLogic.PlugIns;
using MUnique.OpenMU.GameLogic.PlugIns.ChatCommands;
using MUnique.OpenMU.GameLogic.Views.CashShop;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// Delivers the VIP pass of the cash shop by granting the VIP status (<see cref="Stats.IsVip"/>) to the account,
/// or extending it, like the chat command /setvip does.
/// </summary>
/// <remarks>
/// The VIP days are the duration of the product in whole days, e.g. 7 or 30, times its quantity; a product without
/// duration grants its quantity in days, like the catalogs before the durations. The pass never reaches the inventory.
/// The item is the 30-Day Pass of the client (14/126), whose picture the shop shows.
/// </remarks>
[PlugIn]
[Display(Name = nameof(PlugInResources.VipDeliveryPlugIn_Name), Description = nameof(PlugInResources.VipDeliveryPlugIn_Description), ResourceType = typeof(PlugInResources))]
[Guid("3C7D27B1-3AC1-4D60-83A3-C79C8ED876DA")]
public class VipDeliveryPlugIn : ICashShopProductDeliveryPlugIn
{
    /// <summary>
    /// The item of the VIP pass.
    /// </summary>
    public static readonly ItemIdentifier VipPass = new(126, 14);

    /// <inheritdoc />
    public ItemIdentifier Key => VipPass;

    /// <summary>
    /// Gets the VIP days which the product grants.
    /// </summary>
    /// <param name="product">The product.</param>
    /// <returns>The days; 0, if the product can't be delivered, e.g. because its duration isn't a whole number of days.</returns>
    public static int GetDays(CashShopProduct product)
    {
        if (product.Quantity <= 0 || product.Duration < TimeSpan.Zero || product.Duration.Ticks % TimeSpan.TicksPerDay != 0)
        {
            return 0;
        }

        return product.Duration == TimeSpan.Zero ? product.Quantity : (int)product.Duration.TotalDays * product.Quantity;
    }

    /// <inheritdoc />
    public bool CanDeliver(CashShopProduct product) => GetDays(product) > 0;

    /// <inheritdoc />
    public ValueTask<CashShopUseResult> DeliverAsync(Player player, CashShopProduct product)
    {
        if (player.Account is null)
        {
            return ValueTask.FromResult(CashShopUseResult.CannotUse);
        }

        SetVipChatCommandPlugIn.GrantVip(player, GetDays(product));
        return ValueTask.FromResult(CashShopUseResult.Success);
    }

    /// <inheritdoc />
    public ValueTask DeliveredAsync(Player player, CashShopProduct product)
    {
        var utcNow = DateTime.UtcNow;
        var validUntil = player.Account?.AttributeGrants
            .Where(g => g.Attribute?.Id == Stats.IsVip.Id && g.IsValidAt(utcNow))
            .Max(g => g.ValidUntil);
        return validUntil is { } until
            ? player.ShowLocalizedBlueMessageAsync(nameof(PlayerMessage.VipStatus), until.ToString("yyyy-MM-dd HH:mm 'UTC'"))
            : ValueTask.CompletedTask;
    }
}
