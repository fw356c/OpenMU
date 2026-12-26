// <copyright file="WebsiteAvatarController.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Web.AdminPanel.API;

using System.Globalization;
using System.IO;
using System.Threading;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using MUnique.OpenMU.Web.AdminPanel.Auth;
using MUnique.OpenMU.Web.AdminPanel.Operations.Avatars;

/// <summary>
/// The API of the website to upload and remove the avatars of the characters of the account which is logged in there.
/// </summary>
/// <remarks>
/// It needs an API key with the <see cref="MUnique.OpenMU.Persistence.AdminAuth.AdminRoles.WebManager"/> role and the
/// function <see cref="WebsitePermissions.Avatar"/>. The website sends the login name of its session: it checked the
/// password at the login (<c>POST /api/website/login</c>), and this server checks that the character belongs to the account.
/// The avatars are read by everybody with <c>GET /api/avatar/{characterName}</c>, see <see cref="AvatarController"/>.
/// </remarks>
/// <param name="operations">The avatar operations.</param>
/// <param name="throttle">The limit of the uploads, which tells how long to wait.</param>
[ApiController]
[Route("api/website/accounts/{loginName}/characters/{characterName}/avatar")]
[Authorize(Policy = AdminPolicies.ApiKeyWebManager)]
public sealed class WebsiteAvatarController(AvatarOperations operations, AvatarUploadThrottle throttle) : ControllerBase
{
    /// <summary>
    /// The limit of a request body: the largest allowed picture and some room, so that a too large picture is
    /// read far enough to be answered with 413 by this controller.
    /// </summary>
    private const int RequestSizeLimit = AvatarImage.MaximumUploadBytes + (64 * 1024);

    /// <summary>
    /// Uploads the avatar of a character; it's published right away and replaces the previous one.
    /// </summary>
    /// <param name="loginName">The login name of the account which is logged in on the website.</param>
    /// <param name="characterName">The name of a character of the account.</param>
    /// <param name="x">The left edge of the square to cut out of the picture, in its pixels; all three or none of x, y and size.</param>
    /// <param name="y">The top edge of the square.</param>
    /// <param name="size">The width and height of the square; without a square, the largest one around the centre is taken.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>
    /// <c>200</c> with the address and the entity tag of the new avatar; <c>400</c>, if the body isn't a PNG, JPEG or WebP
    /// picture of at most 4096x4096 pixels or the square doesn't fit; <c>404</c>, if the account has no character of this name;
    /// <c>413</c>, if the body is larger than 2 MiB; <c>429</c> with <c>Retry-After</c>, if the account uploaded 10 avatars in the last hour.
    /// </returns>
    /// <remarks>The body is the file itself, not a form, e.g. with <c>Content-Type: image/png</c>.</remarks>
    [HttpPut]
    [RequestSizeLimit(RequestSizeLimit)]
    public async Task<IActionResult> UploadAsync(string loginName, string characterName, [FromQuery] int? x, [FromQuery] int? y, [FromQuery] int? size, CancellationToken cancellationToken)
    {
        AvatarCrop? crop = null;
        if (x is not null || y is not null || size is not null)
        {
            if (x is not { } left || y is not { } top || size is not { } side)
            {
                return this.BadRequest(new { error = "Give all of x, y and size, or none of them." });
            }

            crop = new AvatarCrop(left, top, side);
        }

        using var body = new MemoryStream();
        var buffer = new byte[81920];
        int read;
        while ((read = await this.Request.Body.ReadAsync(buffer, cancellationToken).ConfigureAwait(false)) > 0)
        {
            if (body.Length + read > AvatarImage.MaximumUploadBytes)
            {
                return this.StatusCode(StatusCodes.Status413PayloadTooLarge);
            }

            await body.WriteAsync(buffer.AsMemory(0, read), cancellationToken).ConfigureAwait(false);
        }

        var change = await operations.UploadAsync(loginName, characterName, body.GetBuffer().AsMemory(0, (int)body.Length), crop, cancellationToken).ConfigureAwait(false);
        switch (change.Status)
        {
            case AvatarUploadStatus.Saved:
                return this.Ok(new { characterName = change.CharacterName, url = $"/api/avatar/{Uri.EscapeDataString(change.CharacterName!)}", etag = change.ETag });
            case AvatarUploadStatus.RateLimited:
                var seconds = (int)Math.Ceiling(throttle.GetRetryAfter(loginName, DateTime.UtcNow).TotalSeconds);
                this.Response.Headers.RetryAfter = Math.Max(1, seconds).ToString(CultureInfo.InvariantCulture);
                return this.StatusCode(StatusCodes.Status429TooManyRequests, new { status = change.Status.ToString() });
            default:
                return this.NotFound();
        }
    }

    /// <summary>
    /// Removes the avatar of a character.
    /// </summary>
    /// <param name="loginName">The login name of the account which is logged in on the website.</param>
    /// <param name="characterName">The name of a character of the account.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns><c>204</c>, if the character has no avatar now (also when it had none); <c>404</c>, if the account has no character of this name.</returns>
    [HttpDelete]
    public async Task<IActionResult> DeleteAsync(string loginName, string characterName, CancellationToken cancellationToken)
    {
        var change = await operations.DeleteOwnAsync(loginName, characterName, cancellationToken).ConfigureAwait(false);
        return change.Status == AvatarUploadStatus.CharacterNotFound ? this.NotFound() : this.NoContent();
    }
}
