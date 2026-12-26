// <copyright file="AvatarApiTests.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Web.Tests.Api;

using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using MUnique.OpenMU.Persistence.AdminAuth;
using MUnique.OpenMU.Web.AdminPanel.Auth;
using MUnique.OpenMU.Web.AdminPanel.Operations.Avatars;
using MUnique.OpenMU.Web.Tests.Mcp;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;

/// <summary>
/// Exercises the avatar API over HTTP: the public read and the upload and removal by a website key.
/// The host has the account "tester" with the character "Hero".
/// </summary>
[TestFixture]
public sealed class AvatarApiTests : IDisposable
{
    private const string WebsiteKey = "omu_website-key-for-avatar-api-tests";
    private const string UploadPath = "/api/website/accounts/tester/characters/Hero/avatar";

    private McpIntegrationTests _host = null!;
    private HttpClient _anonymous = null!;
    private HttpClient _website = null!;

    /// <summary>Starts an isolated HTTP host with a website key which may upload avatars.</summary>
    /// <returns>The task.</returns>
    [SetUp]
    public async Task SetUpAsync()
    {
        this._host = new McpIntegrationTests();
        await this._host.SetUpAsync().ConfigureAwait(false);
        var baseAddress = new Uri(this._host.App.Urls.Single());
        this._anonymous = new HttpClient(new HttpClientHandler { UseProxy = false }) { BaseAddress = baseAddress };
        this._website = new HttpClient(new HttpClientHandler { UseProxy = false }) { BaseAddress = baseAddress };
        this._website.DefaultRequestHeaders.Add("X-Api-Key", WebsiteKey);
        await this._host.App.Services.GetRequiredService<IApiKeyRepository>().AddAsync(new ApiKey
        {
            Id = Guid.NewGuid(),
            Name = "test-website",
            KeyHash = ApiKeyGenerator.Hash(WebsiteKey),
            Roles = AdminRoles.WebManager,
            AllowedToolGroups = WebsitePermissions.Avatar,
        }).ConfigureAwait(false);
    }

    /// <summary>Stops the isolated host and deletes its avatars.</summary>
    /// <returns>The task.</returns>
    [TearDown]
    public async Task TearDownAsync()
    {
        var directory = this._host.App.Services.GetRequiredService<AvatarStore>().DirectoryPath;
        this.Dispose();
        await this._host.TearDownAsync().ConfigureAwait(false);
        if (Directory.Exists(directory))
        {
            Directory.Delete(directory, true);
        }
    }

    /// <summary>Disposes the HTTP clients owned by this fixture.</summary>
    public void Dispose()
    {
        this._anonymous?.Dispose();
        this._website?.Dispose();
        GC.SuppressFinalize(this);
    }

    /// <summary>
    /// Without an avatar, the read answers 404; after an upload, everybody gets the PNG with its entity tag, and a
    /// request with that tag gets 304. After the removal, it's 404 again.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task UploadReadAndRemoveAsync()
    {
        using var before = await this._anonymous.GetAsync("/api/avatar/Hero").ConfigureAwait(false);
        Assert.That(before.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));

        using var upload = await this.UploadAsync(UploadPath + "?x=10&y=0&size=100", CreatePicture(200, 100)).ConfigureAwait(false);
        Assert.That(upload.StatusCode, Is.EqualTo(HttpStatusCode.OK), await upload.Content.ReadAsStringAsync().ConfigureAwait(false));
        var answer = await upload.Content.ReadFromJsonAsync<JsonElement>().ConfigureAwait(false);
        Assert.That(answer.GetProperty("url").GetString(), Is.EqualTo("/api/avatar/Hero"));
        var etag = answer.GetProperty("etag").GetString();

        using var read = await this._anonymous.GetAsync("/api/avatar/hero").ConfigureAwait(false);
        Assert.That(read.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(read.Content.Headers.ContentType?.MediaType, Is.EqualTo("image/png"));
        Assert.That(read.Headers.ETag?.Tag, Is.EqualTo($"\"{etag}\""));
        Assert.That(read.Headers.CacheControl?.Public, Is.True);
        Assert.That(read.Headers.CacheControl?.MaxAge, Is.EqualTo(TimeSpan.FromMinutes(5)));
        var png = await read.Content.ReadAsByteArrayAsync().ConfigureAwait(false);
        Assert.That((Image.Identify(png).Width, Image.Identify(png).Height), Is.EqualTo((128, 128)));

        using var conditional = new HttpRequestMessage(HttpMethod.Get, "/api/avatar/Hero");
        conditional.Headers.IfNoneMatch.Add(new EntityTagHeaderValue($"\"{etag}\""));
        using var notModified = await this._anonymous.SendAsync(conditional).ConfigureAwait(false);
        Assert.That(notModified.StatusCode, Is.EqualTo(HttpStatusCode.NotModified));

        using var delete = await this._website.DeleteAsync(UploadPath).ConfigureAwait(false);
        Assert.That(delete.StatusCode, Is.EqualTo(HttpStatusCode.NoContent));
        using var after = await this._anonymous.GetAsync("/api/avatar/Hero").ConfigureAwait(false);
        Assert.That(after.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
    }

    /// <summary>
    /// The upload needs the website key, refuses characters of other accounts, files which aren't pictures and files over 2 MiB.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task UploadIsCheckedAsync()
    {
        using var anonymous = new ByteArrayContent(CreatePicture(50, 50));
        using var withoutKey = await this._anonymous.PutAsync(UploadPath, anonymous).ConfigureAwait(false);
        using var foreignCharacter = await this.UploadAsync("/api/website/accounts/tester/characters/Villain/avatar", CreatePicture(50, 50)).ConfigureAwait(false);
        using var notAPicture = await this.UploadAsync(UploadPath, "GIF89a not really"u8.ToArray()).ConfigureAwait(false);
        using var partialCrop = await this.UploadAsync(UploadPath + "?x=1", CreatePicture(50, 50)).ConfigureAwait(false);
        using var tooLarge = await this.UploadAsync(UploadPath, new byte[AvatarImage.MaximumUploadBytes + 1]).ConfigureAwait(false);

        Assert.That(withoutKey.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
        Assert.That(foreignCharacter.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
        Assert.That(notAPicture.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        Assert.That(partialCrop.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        Assert.That(tooLarge.StatusCode, Is.EqualTo(HttpStatusCode.RequestEntityTooLarge));
    }

    private static byte[] CreatePicture(int width, int height)
    {
        using var image = new Image<Rgba32>(width, height, Color.Purple.ToPixel<Rgba32>());
        using var stream = new MemoryStream();
        image.SaveAsJpeg(stream);
        return stream.ToArray();
    }

    private async Task<HttpResponseMessage> UploadAsync(string path, byte[] data)
    {
        using var content = new ByteArrayContent(data);
        content.Headers.ContentType = new MediaTypeHeaderValue("image/jpeg");
        return await this._website.PutAsync(path, content).ConfigureAwait(false);
    }
}
