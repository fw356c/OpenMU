// <copyright file="AvatarChange.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Web.AdminPanel.Operations.Avatars;

/// <summary>
/// The result of an upload or a removal of an avatar by the website, as it's also recorded in the audit history.
/// </summary>
/// <param name="Status">The status.</param>
/// <param name="CharacterName">The stored name of the character; <c>null</c>, if the account has no character of the name.</param>
/// <param name="ETag">The entity tag of the new avatar, without quotes; <c>null</c>, if none was saved.</param>
public sealed record AvatarChange(AvatarUploadStatus Status, string? CharacterName, string? ETag);
