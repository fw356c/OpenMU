// <copyright file="WebsiteOverview.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Web.AdminPanel.Operations.Website;

/// <summary>
/// The overview of the server for the front page of a website: totals, the castle owner, the best guilds, the staff and the rates.
/// </summary>
/// <param name="Accounts">The number of accounts.</param>
/// <param name="Characters">The number of characters.</param>
/// <param name="Guilds">The number of guilds.</param>
/// <param name="CastleOwner">The guild which owns the castle of the castle siege; <c>null</c>, if no guild owns it.</param>
/// <param name="GuildRanking">The best guilds, by score and number of members.</param>
/// <param name="Staff">The game masters, with whether their account is in the game.</param>
/// <param name="Rates">The rates of the server: experience, drops, resets, jewels and combinations.</param>
public sealed record WebsiteOverview(
    int Accounts,
    int Characters,
    int Guilds,
    WebsiteGuild? CastleOwner,
    IReadOnlyList<WebsiteGuild> GuildRanking,
    IReadOnlyList<WebsiteStaffMember> Staff,
    WebsiteRates Rates);

/// <summary>
/// A guild, as a website shows it.
/// </summary>
/// <param name="Rank">The place in the guild ranking; 0 for the castle owner.</param>
/// <param name="Name">The name of the guild.</param>
/// <param name="Master">The name of the guild master; <c>null</c>, if the guild has none.</param>
/// <param name="Members">The number of members.</param>
/// <param name="Score">The score of the guild.</param>
/// <param name="Logo">
/// The guild mark as 64 hexadecimal digits: 8 rows of 8 pixels, one digit per pixel, which is the index of the color of
/// the game's guild mark palette (0 = transparent); <c>null</c>, if the guild has no mark.
/// </param>
public sealed record WebsiteGuild(int Rank, string Name, string? Master, int Members, int Score, string? Logo);

/// <summary>
/// A member of the staff of the server, i.e. a game master character.
/// </summary>
/// <param name="Name">The name of the character.</param>
/// <param name="IsOnline">A value indicating whether the account of the character is in the game.</param>
public sealed record WebsiteStaffMember(string Name, bool IsOnline);
