// <copyright file="AvatarUploadStatus.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Web.AdminPanel.Operations.Avatars;

/// <summary>
/// The result of an upload or a removal of an avatar by the website.
/// </summary>
public enum AvatarUploadStatus
{
    /// <summary>
    /// The avatar was saved, or removed.
    /// </summary>
    Saved,

    /// <summary>
    /// The account doesn't exist or has no character of this name.
    /// </summary>
    CharacterNotFound,

    /// <summary>
    /// The account uploaded too many avatars recently, see <see cref="AvatarUploadThrottle"/>.
    /// </summary>
    RateLimited,

    /// <summary>
    /// The character has no avatar which could be removed.
    /// </summary>
    NoAvatar,
}
