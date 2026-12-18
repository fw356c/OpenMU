// <copyright file="GameMasterSummary.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence;

/// <summary>
/// A character with the game master status, with the login name of its account.
/// </summary>
/// <param name="CharacterName">The name of the character.</param>
/// <param name="LoginName">The login name of the account of the character.</param>
public sealed record GameMasterSummary(string CharacterName, string LoginName);
