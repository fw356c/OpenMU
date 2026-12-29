// <copyright file="WebsiteRates.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Web.AdminPanel.Operations.Website;

/// <summary>
/// The rates of the server, as its configuration defines them, for the information and VIP pages of a website.
/// </summary>
/// <param name="Experience">The experience rate, e.g. 600 for 600x.</param>
/// <param name="VipExperienceBonus">The experience bonus of VIP accounts in percent; 0 without a bonus.</param>
/// <param name="ItemDrop">The chance in percent that a killed monster drops a random item; <c>null</c>, if it isn't defined.</param>
/// <param name="VipItemDropBonus">The bonus of VIP accounts to the item drop chances in percent; 0 without a bonus.</param>
/// <param name="MaximumLevel">The maximum character level.</param>
/// <param name="ExperienceByResets">The share of the experience by the number of resets; empty, if resets don't change it.</param>
/// <param name="Reset">The rules of the character reset; <c>null</c>, if there is no reset.</param>
/// <param name="AccountLimits">The limits which are different for VIP accounts.</param>
/// <param name="Jewels">The success rates of the jewels which are applied to items.</param>
/// <param name="Mixes">The combinations of the chaos machine and the other combination NPCs.</param>
public sealed record WebsiteRates(
    double Experience,
    double VipExperienceBonus,
    double? ItemDrop,
    double VipItemDropBonus,
    int MaximumLevel,
    IReadOnlyList<WebsiteResetExperience> ExperienceByResets,
    WebsiteReset? Reset,
    IReadOnlyList<WebsiteAccountLimit> AccountLimits,
    IReadOnlyList<WebsiteJewelRate> Jewels,
    IReadOnlyList<WebsiteMixRate> Mixes);

/// <summary>
/// The share of the experience which a character gets with a number of resets.
/// </summary>
/// <param name="MinimumResets">The first number of resets.</param>
/// <param name="MaximumResets">The last number of resets; <c>null</c>, if there is no limit.</param>
/// <param name="Percent">The share of the experience in percent.</param>
public sealed record WebsiteResetExperience(int MinimumResets, int? MaximumResets, double Percent);

/// <summary>
/// The rules of the character reset.
/// </summary>
/// <param name="RequiredLevel">The required character level.</param>
/// <param name="Limit">The maximum number of resets; <c>null</c>, if there is no limit.</param>
/// <param name="VipKeepsPosition">A value indicating whether VIP characters stay where they are, when others are moved to their home map.</param>
/// <param name="Points">The points which a reset gives, by the number of the reset.</param>
public sealed record WebsiteReset(int RequiredLevel, int? Limit, bool VipKeepsPosition, IReadOnlyList<WebsiteResetPoints> Points);

/// <summary>
/// The points which a reset gives from a certain number of the reset on.
/// </summary>
/// <param name="FromReset">The first reset which gives these points.</param>
/// <param name="Points">The points of a normal account.</param>
/// <param name="VipPoints">The points of a VIP account.</param>
public sealed record WebsiteResetPoints(int FromReset, int Points, int VipPoints);

/// <summary>
/// A limit of an account.
/// </summary>
/// <param name="Limit">The key of the limit: <c>offlineLevelingHours</c>, <c>offlineStoreHours</c> or <c>vaultPages</c>.</param>
/// <param name="Free">The value of a normal account.</param>
/// <param name="Vip">The value of a VIP account.</param>
public sealed record WebsiteAccountLimit(string Limit, int Free, int Vip);

/// <summary>
/// The success rate of a jewel which is applied to an item.
/// </summary>
/// <param name="Jewel">The key of the jewel, e.g. <c>bless</c>, <c>soul</c>, <c>life</c> or <c>harmony</c>.</param>
/// <param name="SuccessRate">The success rate in percent.</param>
/// <param name="LuckBonus">The bonus in percentage points for an item with luck.</param>
/// <param name="MaximumItemLevel">The level up to which the jewel raises the item; <c>null</c> for the jewels which don't raise the level.</param>
/// <param name="ResetsFromItemLevel">The level from which on a failure sets the item to +0; <c>null</c> for the jewels which don't raise the level.</param>
public sealed record WebsiteJewelRate(string Jewel, double SuccessRate, int LuckBonus, int? MaximumItemLevel, int? ResetsFromItemLevel);

/// <summary>
/// The success rate of a combination, by the settings of the combination.
/// </summary>
/// <remarks>
/// Combinations with rules of their own, e.g. the event tickets, only have the number and the name here.
/// </remarks>
/// <param name="Number">The number of the combination.</param>
/// <param name="Name">The name of the combination.</param>
/// <param name="SuccessRate">The success rate in percent; <c>null</c>, if the combination has no settings.</param>
/// <param name="MaximumSuccessRate">The maximum success rate in percent.</param>
/// <param name="LuckBonus">The bonus in percentage points for an item with luck.</param>
/// <param name="ExcellentBonus">The bonus (or the penalty, if negative) for an excellent item.</param>
/// <param name="AncientBonus">The bonus (or the penalty, if negative) for an ancient item.</param>
/// <param name="GuardianBonus">The bonus (or the penalty, if negative) for an item which can have the option of level 380.</param>
/// <param name="ItemLevelBonus">The bonus for each level of the item above the required one.</param>
/// <param name="JewelBonus">The bonus for each additional jewel of bless or soul.</param>
/// <param name="Price">The price in zen.</param>
/// <param name="PricePerPercent">The price in zen for each percent of the success rate, in addition to <paramref name="Price"/>.</param>
public sealed record WebsiteMixRate(
    int Number,
    string Name,
    int? SuccessRate,
    int MaximumSuccessRate,
    int LuckBonus,
    int ExcellentBonus,
    int AncientBonus,
    int GuardianBonus,
    int ItemLevelBonus,
    int JewelBonus,
    int Price,
    int PricePerPercent);
