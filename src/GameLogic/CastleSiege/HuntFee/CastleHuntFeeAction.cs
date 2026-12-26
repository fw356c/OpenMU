// <copyright file="CastleHuntFeeAction.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.CastleSiege.HuntFee;

using MUnique.OpenMU.GameLogic.PlugIns;
using MUnique.OpenMU.GameLogic.Views.CastleSiege;

/// <summary>
/// Shows and sets the entry fee of the Land of Trials in the window of its guard.
/// </summary>
public sealed class CastleHuntFeeAction
{
    private readonly CastleSiegeTaxProvider _taxProvider = new();

    /// <summary>
    /// Shows the entry fee and its limits to the player.
    /// </summary>
    /// <param name="player">The player.</param>
    /// <param name="context">The castle siege context.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    public async ValueTask ShowInfoAsync(Player player, CastleSiegeContext? context)
    {
        if (context is not { Configuration.Enabled: true }
            || !player.OpenedNpc.IsNpcOf<CastleSiegeLandOfTrialsGuardTalkPlugIn>(player.GameContext))
        {
            return;
        }

        var info = await this.GetInfoAsync(player, context).ConfigureAwait(false);
        await player.InvokeViewPlugInAsync<ICastleHuntFeeViewPlugIn>(view => view.ShowHuntFeeInfoAsync(info)).ConfigureAwait(false);
    }

    /// <summary>
    /// Sets the entry fee, if the player is the guild master of the castle owner.
    /// </summary>
    /// <param name="player">The player.</param>
    /// <param name="context">The castle siege context.</param>
    /// <param name="fee">The fee.</param>
    /// <param name="isOpenToOthers">If set to <c>true</c>, players outside of the guild and alliance of the castle owner may enter.</param>
    /// <returns>The result.</returns>
    public async ValueTask<CastleHuntFeeSetResult> SetAsync(Player player, CastleSiegeContext? context, CastleHuntFee fee, bool isOpenToOthers)
    {
        var result = await this.TrySetAsync(player, context, fee, isOpenToOthers).ConfigureAwait(false);
        await player.InvokeViewPlugInAsync<ICastleHuntFeeViewPlugIn>(view => view.ShowHuntFeeSetResultAsync(result)).ConfigureAwait(false);
        if (result == CastleHuntFeeSetResult.Success)
        {
            await this.ShowInfoAsync(player, context).ConfigureAwait(false);
        }

        return result;
    }

    /// <summary>
    /// Gets the information about the fee for the player.
    /// </summary>
    /// <param name="player">The player.</param>
    /// <param name="context">The castle siege context.</param>
    /// <returns>The information.</returns>
    internal async ValueTask<CastleHuntFeeInfo> GetInfoAsync(Player player, CastleSiegeContext context)
    {
        var configuration = CastleHuntFeeFeaturePlugIn.GetConfiguration(player.GameContext) ?? CreateDisabledConfiguration();
        var isOwnerGuildMaster = await this._taxProvider.IsOwnerGuildMasterAsync(player, context).ConfigureAwait(false);
        var isExempt = !isOwnerGuildMaster && await this._taxProvider.IsExemptAsync(player, context).ConfigureAwait(false);
        return new CastleHuntFeeInfo(
            isOwnerGuildMaster,
            isExempt,
            context.SiegeData.IsHuntZoneEnabled,
            context.SiegeData.HuntFeeVersion,
            CastleHuntFeeService.GetFee(context, configuration),
            configuration);
    }

    /// <summary>
    /// Creates the configuration which is shown when the feature is disabled: zen only, up to the limit of the senior.
    /// </summary>
    private static CastleHuntFeeConfiguration CreateDisabledConfiguration() => new()
    {
        IsWCoinCAllowed = false,
        IsWCoinPAllowed = false,
        IsGoblinPointsAllowed = false,
        MaximumZen = CastleSiegeTaxProvider.MaximumHuntTax,
        AllowedItems = [],
    };

    private async ValueTask<CastleHuntFeeSetResult> TrySetAsync(Player player, CastleSiegeContext? context, CastleHuntFee fee, bool isOpenToOthers)
    {
        if (context is not { Configuration.Enabled: true }
            || CastleHuntFeeFeaturePlugIn.GetConfiguration(player.GameContext) is not { } configuration)
        {
            return CastleHuntFeeSetResult.Disabled;
        }

        if (!player.OpenedNpc.IsNpcOf<CastleSiegeLandOfTrialsGuardTalkPlugIn>(player.GameContext))
        {
            return CastleHuntFeeSetResult.Invalid;
        }

        var validationResult = CastleHuntFeeService.Validate(fee, configuration);
        var ownerGuildId = await CastleSiegeTaxProvider.GetPersistentGuildMasterIdAsync(player).ConfigureAwait(false);
        await context.ExecutionLock.WaitAsync().ConfigureAwait(false);
        try
        {
            var data = context.SiegeData;
            if (!data.IsOccupied || ownerGuildId is null || ownerGuildId != data.OwnerGuildId)
            {
                return CastleHuntFeeSetResult.NotOwnerGuildMaster;
            }

            if (context.CurrentState == CastleSiegeState.Start)
            {
                return CastleHuntFeeSetResult.Invalid;
            }

            if (validationResult != CastleHuntFeeSetResult.Success)
            {
                return validationResult;
            }

            data.TaxHunt = fee.Zen;
            data.HuntFeeWCoinC = fee.WCoinC;
            data.HuntFeeWCoinP = fee.WCoinP;
            data.HuntFeeGoblinPoints = fee.GoblinPoints;
            data.IsHuntZoneEnabled = isOpenToOthers;
            context.HuntFeeItems = fee.Items.ToList();
            CastleHuntFeeService.IncrementFeeVersion(data);
            await context.SaveOwnerAsync().ConfigureAwait(false);
            player.Logger.LogInformation(
                "Castle hunt zone fee: {player} set the fee to {fee}, open to others: {isOpenToOthers}, version {version}.",
                player,
                fee,
                isOpenToOthers,
                data.HuntFeeVersion);
            return CastleHuntFeeSetResult.Success;
        }
        finally
        {
            context.ExecutionLock.Release();
        }
    }
}
