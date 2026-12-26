// <copyright file="AvatarController.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Web.AdminPanel.API;

using System.Threading;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Net.Http.Headers;
using MUnique.OpenMU.Web.AdminPanel.Operations.Avatars;

/// <summary>
/// The public API of the avatars of the characters, which the website and the game client show.
/// </summary>
/// <param name="operations">The avatar operations.</param>
[ApiController]
[Route("api/avatar")]
public sealed class AvatarController(AvatarOperations operations) : ControllerBase
{
    /// <summary>
    /// The value of the <c>Cache-Control</c> header of an avatar: caches may keep it for 5 minutes.
    /// </summary>
    private const string AvatarCacheControl = "public, max-age=300";

    /// <summary>
    /// The value of the <c>Cache-Control</c> header of a missing avatar, which may be uploaded at any time.
    /// </summary>
    private const string MissingAvatarCacheControl = "public, max-age=60";

    /// <summary>
    /// Gets the avatar of a character, without authentication.
    /// </summary>
    /// <param name="characterName">The name of the character; the case doesn't matter.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>
    /// <c>200</c> with the PNG of 128x128 pixels, its <c>ETag</c> and <c>Last-Modified</c>; <c>304</c>, if it matches
    /// <c>If-None-Match</c>; <c>404</c>, if the character doesn't exist or has no avatar.
    /// </returns>
    [HttpGet("{characterName}")]
    [HttpHead("{characterName}")]
    [AllowAnonymous]
    public async Task<IActionResult> GetAsync(string characterName, CancellationToken cancellationToken)
    {
        var avatar = await operations.ReadAsync(characterName, cancellationToken).ConfigureAwait(false);
        this.Response.Headers.XContentTypeOptions = "nosniff";
        if (avatar is null)
        {
            this.Response.Headers.CacheControl = MissingAvatarCacheControl;
            return this.NotFound();
        }

        this.Response.Headers.CacheControl = AvatarCacheControl;

        // The file result answers If-None-Match (and If-Modified-Since) with 304 Not Modified by itself.
        return this.File(avatar.Png, "image/png", new DateTimeOffset(avatar.UpdatedAt, TimeSpan.Zero), new EntityTagHeaderValue($"\"{avatar.ETag}\""));
    }
}
