// <copyright file="AvatarFile.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Web.AdminPanel.Operations.Avatars;

/// <summary>
/// The stored avatar of a character.
/// </summary>
/// <param name="CharacterName">The name of the character, as it is stored.</param>
/// <param name="Png">The PNG of the avatar, <see cref="AvatarImage.Size"/> pixels wide and high.</param>
/// <param name="ETag">The entity tag of the avatar: a hash of <paramref name="Png"/>, without quotes.</param>
/// <param name="UpdatedAt">The time of the upload (UTC).</param>
public sealed record AvatarFile(string CharacterName, byte[] Png, string ETag, DateTime UpdatedAt);
