// <copyright file="CastleHuntFee.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.CastleSiege.HuntFee;

/// <summary>
/// The entry fee of the Land of Trials.
/// </summary>
/// <param name="Zen">The zen.</param>
/// <param name="WCoinC">The WCoin (C).</param>
/// <param name="WCoinP">The WCoin (P).</param>
/// <param name="GoblinPoints">The goblin points.</param>
/// <param name="Items">The items.</param>
public sealed record CastleHuntFee(int Zen, int WCoinC, int WCoinP, int GoblinPoints, IReadOnlyList<CastleHuntFeeItem> Items)
{
    /// <summary>
    /// Gets a fee of nothing.
    /// </summary>
    public static CastleHuntFee Free { get; } = new(0, 0, 0, 0, []);

    /// <summary>
    /// Gets a value indicating whether the fee asks for nothing.
    /// </summary>
    public bool IsFree => this.Zen <= 0 && this.WCoinC <= 0 && this.WCoinP <= 0 && this.GoblinPoints <= 0 && this.Items.Count == 0;

    /// <summary>
    /// Gets the amount of a coin type.
    /// </summary>
    /// <param name="coinType">The coin type.</param>
    /// <returns>The amount.</returns>
    public int GetCoins(CastleHuntFeeCoinType coinType) => coinType switch
    {
        CastleHuntFeeCoinType.Zen => this.Zen,
        CastleHuntFeeCoinType.WCoinC => this.WCoinC,
        CastleHuntFeeCoinType.WCoinP => this.WCoinP,
        CastleHuntFeeCoinType.GoblinPoints => this.GoblinPoints,
        _ => 0,
    };

    /// <inheritdoc />
    public override string ToString()
        => $"{this.Zen} zen, {this.WCoinC} WCoin (C), {this.WCoinP} WCoin (P), {this.GoblinPoints} goblin points, items: [{string.Join(", ", this.Items)}]";
}
