// <copyright file="VaultPageStoringRestrictionPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.VaultPages;

using System.ComponentModel;
using System.Runtime.InteropServices;
using MUnique.OpenMU.GameLogic.PlugIns;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// Prevents storing items on a page of the vault above the number of pages of the account, e.g. after its VIP ended.
/// The items which are on such a page can still be withdrawn and moved on the page.
/// </summary>
[PlugIn]
[Display(Name = nameof(PlugInResources.VaultPageStoringRestrictionPlugIn_Name), Description = nameof(PlugInResources.VaultPageStoringRestrictionPlugIn_Description), ResourceType = typeof(PlugInResources))]
[Guid("A4C71E93-5B28-4F6D-8E30-9B7D1C2E4F58")]
public class VaultPageStoringRestrictionPlugIn : IItemMovingPlugIn
{
    /// <inheritdoc />
    public void ItemMoving(Player player, Item item, Storages targetStorage, int slot, CancelEventArgs eventArgs)
    {
        if (targetStorage != Storages.Vault
            || player.Vault is not { } vault
            || vault.ItemStorage.Items.Contains(item)
            || !VaultPagesAction.IsWithdrawOnly(player))
        {
            return;
        }

        eventArgs.Cancel = true;
        _ = player.ShowLocalizedBlueMessageAsync(nameof(PlayerMessage.VaultPageWithdrawOnly)).AsTask();
    }
}
