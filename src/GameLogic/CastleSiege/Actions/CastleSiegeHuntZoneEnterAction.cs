// <copyright file="CastleSiegeHuntZoneEnterAction.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.CastleSiege.Actions;

using MUnique.OpenMU.GameLogic.CastleSiege.HuntFee;
using MUnique.OpenMU.GameLogic.PlayerActions;
using MUnique.OpenMU.GameLogic.PlugIns;

/// <summary>
/// Enters the Castle Siege hunting zone.
/// </summary>
public sealed class CastleSiegeHuntZoneEnterAction
{
    private readonly CastleSiegeTaxProvider _taxProvider = new();

    /// <summary>
    /// Tries to charge the configured entry fee and warp the player to the Land of Trials.
    /// </summary>
    /// <param name="player">The entering player.</param>
    /// <param name="context">The Castle Siege context.</param>
    /// <returns><see langword="true"/> when the player entered the map.</returns>
    public async ValueTask<bool> EnterAsync(Player player, CastleSiegeContext? context)
        => await this.EnterAsync(player, context, null).ConfigureAwait(false) == CastleHuntZoneEnterResult.Success;

    /// <summary>
    /// Tries to charge the configured entry fee and warp the player to the Land of Trials.
    /// </summary>
    /// <remarks>
    /// With the <see cref="CastleHuntFeeFeaturePlugIn"/>, the fee may contain coins and items besides zen; a client
    /// without a window for them (which doesn't send the version of the fee) pays them, too.
    /// </remarks>
    /// <param name="player">The entering player.</param>
    /// <param name="context">The Castle Siege context.</param>
    /// <param name="expectedFeeVersion">The version of the fee which the client showed; <see langword="null"/>, if the client doesn't know it.</param>
    /// <returns>The result.</returns>
    public async ValueTask<CastleHuntZoneEnterResult> EnterAsync(Player player, CastleSiegeContext? context, int? expectedFeeVersion)
    {
        if (context is not { Configuration.Enabled: true }
            || !player.OpenedNpc.IsNpcOf<CastleSiegeLandOfTrialsGuardTalkPlugIn>(player.GameContext)
            || player.CurrentMap?.Definition.Number != context.Configuration.CastleSiegeMapDefinition?.Number
            || context.Configuration.LandOfTrialsMapDefinition is not { } targetMap
            || targetMap.ExitGates.FirstOrDefault() is not { } targetGate)
        {
            return CastleHuntZoneEnterResult.Other;
        }

        if (targetMap.TryGetRequirementError(player, out var errorMessage))
        {
            await player.ShowBlueMessageAsync(errorMessage).ConfigureAwait(false);
            return CastleHuntZoneEnterResult.Other;
        }

        CastleHuntZoneEnterResult result;
        if (CastleHuntFeeFeaturePlugIn.GetConfiguration(player.GameContext) is { } configuration)
        {
            result = await CastleHuntFeeService.TryChargeAsync(player, context, configuration, expectedFeeVersion).ConfigureAwait(false);
        }
        else if (await this._taxProvider.TryPayHuntEntryFeeAsync(player, context).ConfigureAwait(false))
        {
            result = CastleHuntZoneEnterResult.Success;
        }
        else
        {
            var fee = await this._taxProvider.GetHuntEntryFeeAsync(player, context).ConfigureAwait(false);
            result = fee > player.Money ? CastleHuntZoneEnterResult.NotEnoughZen : CastleHuntZoneEnterResult.Other;
        }

        if (result != CastleHuntZoneEnterResult.Success)
        {
            await ShowFailureMessageAsync(player, targetMap, result).ConfigureAwait(false);
            return result;
        }

        player.OpenedNpc = null;
        await player.WarpToAsync(targetGate).ConfigureAwait(false);
        return result;
    }

    private static async ValueTask ShowFailureMessageAsync(Player player, GameMapDefinition targetMap, CastleHuntZoneEnterResult result)
    {
        var messageKey = result switch
        {
            CastleHuntZoneEnterResult.NotEnoughZen => nameof(PlayerMessage.NotEnoughMoneyToEnter),
            CastleHuntZoneEnterResult.NotEnoughCoins => nameof(PlayerMessage.CastleHuntFeeNotEnoughCoins),
            CastleHuntZoneEnterResult.MissingItems => nameof(PlayerMessage.CastleHuntFeeMissingItems),
            CastleHuntZoneEnterResult.FeeChanged => nameof(PlayerMessage.CastleHuntFeeChanged),
            CastleHuntZoneEnterResult.Closed => nameof(PlayerMessage.CastleHuntFeeClosed),
            _ => null,
        };

        if (messageKey is not null)
        {
            await player.ShowLocalizedBlueMessageAsync(messageKey, targetMap.Name.GetTranslation(player.Culture)).ConfigureAwait(false);
        }
    }
}
