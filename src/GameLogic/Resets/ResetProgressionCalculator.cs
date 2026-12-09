// <copyright file="ResetProgressionCalculator.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.Resets;

/// <summary>
/// Calculates costs and rewards for the next character reset.
/// </summary>
public static class ResetProgressionCalculator
{
    /// <summary>
    /// Calculates the reset progression for the next reset.
    /// </summary>
    /// <param name="currentResetCount">The current reset count.</param>
    /// <param name="pointsPerResetOverride">The player-specific points per reset override (0 means not configured).</param>
    /// <param name="configuration">The reset configuration.</param>
    /// <param name="isVip">Whether the account is a VIP, which gets the VIP points of a tier, if it defines them.</param>
    /// <returns>The calculated progression.</returns>
    public static ResetProgression Calculate(int currentResetCount, int pointsPerResetOverride, ResetConfiguration configuration, bool isVip = false)
    {
        var nextResetCount = currentResetCount + 1;
        var requiredZen = Math.Max(0, configuration.RequiredMoney);
        if (configuration.MultiplyRequiredMoneyByResetCount)
        {
            requiredZen *= nextResetCount;
        }

        var pointsForReset = GetPointsForReset(configuration, pointsPerResetOverride, nextResetCount, isVip);
        var totalPointsAfterReset = GetTotalPointsAfterReset(configuration, pointsPerResetOverride, nextResetCount, pointsForReset, isVip);
        var requiredItemAmount = GetRequiredItemAmount(configuration, nextResetCount);

        return new ResetProgression(nextResetCount, requiredZen, requiredItemAmount, pointsForReset, totalPointsAfterReset);
    }

    private static int GetPointsForReset(ResetConfiguration configuration, int pointsPerResetOverride, int nextResetCount, bool isVip)
    {
        if (GetMatchingTier(configuration.PointsTiers, nextResetCount, tier => tier.MinimumResetCount) is { } tier)
        {
            return Math.Max(0, isVip && tier.VipPointsGranted is { } vipPoints ? vipPoints : tier.PointsGranted);
        }

        var pointsPerReset = pointsPerResetOverride == 0 ? configuration.PointsPerReset : pointsPerResetOverride;
        if (configuration.MultiplyPointsByResetCount)
        {
            pointsPerReset *= nextResetCount;
        }

        return Math.Max(0, pointsPerReset);
    }

    private static int GetRequiredItemAmount(ResetConfiguration configuration, int nextResetCount)
    {
        if (configuration.RequiredResetItem is null)
        {
            return 0;
        }

        if (GetMatchingTier(configuration.ItemCostTiers, nextResetCount, tier => tier.MinimumResetCount) is not { } tier)
        {
            return 0;
        }

        return Math.Max(0, tier.RequiredItemAmount);
    }

    private static int GetTotalPointsAfterReset(ResetConfiguration configuration, int pointsPerResetOverride, int nextResetCount, int pointsForReset, bool isVip)
    {
        if (configuration.PointsTiers.Count == 0)
        {
            return pointsForReset;
        }

        long total = 0;
        for (var resetCount = 1; resetCount <= nextResetCount; resetCount++)
        {
            total += GetPointsForReset(configuration, pointsPerResetOverride, resetCount, isVip);
            if (total >= int.MaxValue)
            {
                return int.MaxValue;
            }
        }

        return (int)total;
    }

    private static TTier? GetMatchingTier<TTier>(IEnumerable<TTier> tiers, int resetCount, Func<TTier, int> getMinimumResetCount)
        where TTier : class
    {
        return tiers
            .OrderByDescending(getMinimumResetCount)
            .FirstOrDefault(tier => getMinimumResetCount(tier) <= resetCount);
    }
}
