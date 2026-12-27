// <copyright file="BuffProductDelivery.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.CashShop;

using MUnique.OpenMU.GameLogic.PlugIns;
using MUnique.OpenMU.GameLogic.Views.CashShop;

/// <summary>
/// The delivery of a cash shop product whose item is a buff item, e.g. a seal: like in the original game, using it
/// from the cash shop storage applies its buff directly, instead of putting the item into the inventory.
/// </summary>
/// <remarks>
/// The buff lasts for the duration of the product, e.g. 7 days, or, without one, for the duration of the item's
/// effect times the quantity, e.g. 30 minutes. It replaces an active buff of the same kind, see
/// <see cref="ItemBuffExtensions"/>. It's not a plugin and can't be deactivated. It keeps the time when the buff ends
/// until it's applied, so a new instance is used for every delivery.
/// </remarks>
public sealed class BuffProductDelivery : ICashShopProductDeliveryPlugIn
{
    private DateTime _validUntil;

    /// <inheritdoc />
    public ItemIdentifier Key => default;

    /// <summary>
    /// Gets the duration of the buff which the product applies.
    /// </summary>
    /// <param name="product">The product.</param>
    /// <returns>The duration; <c>null</c>, if the product doesn't apply a buff.</returns>
    public static TimeSpan? GetBuffDuration(CashShopProduct product)
    {
        if (product.ItemDefinition?.ConsumeEffect?.GetItemBuffDuration() is not { } effectDuration
            || product.Quantity <= 0
            || product.Duration < TimeSpan.Zero)
        {
            return null;
        }

        return product.Duration > TimeSpan.Zero ? product.Duration : effectDuration * product.Quantity;
    }

    /// <inheritdoc />
    public bool CanDeliver(CashShopProduct product) => GetBuffDuration(product) is not null;

    /// <inheritdoc />
    public async ValueTask<CashShopUseResult> DeliverAsync(Player player, CashShopProduct product)
    {
        if (GetBuffDuration(product) is not { } duration
            || product.ItemDefinition?.ConsumeEffect is not { } effect
            || !player.CanApplyItemBuff(effect, duration))
        {
            return CashShopUseResult.CannotUse;
        }

        this._validUntil = DateTime.UtcNow + duration;
        await player.KeepItemBuffAsync(effect, this._validUntil).ConfigureAwait(false);
        return CashShopUseResult.Success;
    }

    /// <inheritdoc />
    public async ValueTask DeliveredAsync(Player player, CashShopProduct product)
    {
        if (product.ItemDefinition?.ConsumeEffect is { } effect)
        {
            await player.AddItemBuffEffectAsync(effect, this._validUntil - DateTime.UtcNow).ConfigureAwait(false);
        }
    }
}
