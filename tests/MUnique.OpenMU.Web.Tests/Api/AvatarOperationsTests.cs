// <copyright file="AvatarOperationsTests.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Web.Tests.Api;

using System.IO;
using System.Threading;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.DataModel.Entities;
using MUnique.OpenMU.Persistence;
using MUnique.OpenMU.Persistence.AdminAuth;
using MUnique.OpenMU.Persistence.InMemory;
using MUnique.OpenMU.Web.AdminPanel.Auth;
using MUnique.OpenMU.Web.AdminPanel.Operations;
using MUnique.OpenMU.Web.AdminPanel.Operations.Avatars;
using MUnique.OpenMU.Web.Tests.Mcp;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;

/// <summary>
/// Tests for the <see cref="AvatarOperations"/>: the ownership check, the limit of the uploads and the public read.
/// </summary>
[TestFixture]
public sealed class AvatarOperationsTests
{
    private string _directory = null!;
    private InMemoryPersistenceContextProvider _persistence = null!;
    private GameConfiguration _gameConfiguration = null!;

    /// <summary>
    /// Creates two accounts with a character each, and an empty directory for the avatars.
    /// </summary>
    /// <returns>The task.</returns>
    [SetUp]
    public async Task SetUpAsync()
    {
        this._directory = Path.Combine(Path.GetTempPath(), "openmu-avatar-tests", Guid.NewGuid().ToString("N"));
        this._persistence = new InMemoryPersistenceContextProvider();
        this._gameConfiguration = new MUnique.OpenMU.Persistence.BasicModel.GameConfiguration();
        using var context = this._persistence.CreateNewPlayerContext(this._gameConfiguration);
        foreach (var (loginName, characterName) in new[] { ("owner", "Hero"), ("other", "Villain") })
        {
            var account = context.CreateNew<Account>();
            account.LoginName = loginName;
            var character = context.CreateNew<Character>();
            character.Name = characterName;
            account.Characters.Add(character);
        }

        await context.SaveChangesAsync().ConfigureAwait(false);
    }

    /// <summary>
    /// Deletes the directory of the avatars.
    /// </summary>
    [TearDown]
    public void TearDown()
    {
        if (Directory.Exists(this._directory))
        {
            Directory.Delete(this._directory, true);
        }
    }

    /// <summary>
    /// An account uploads an avatar for its own character, which everybody reads by the name of the character, in any case.
    /// </summary>
    [Test]
    public async Task UploadForOwnCharacterIsPublishedAsync()
    {
        var operations = this.CreateOperations(WebManager(WebsitePermissions.Avatar));

        var change = await operations.UploadAsync("owner", "hero", CreatePng(), null, CancellationToken.None).ConfigureAwait(false);
        var avatar = await operations.ReadAsync("HERO", CancellationToken.None).ConfigureAwait(false);

        Assert.That(change.Status, Is.EqualTo(AvatarUploadStatus.Saved));
        Assert.That(change.CharacterName, Is.EqualTo("Hero"));
        Assert.That(avatar, Is.Not.Null);
        Assert.That(avatar!.ETag, Is.EqualTo(change.ETag));
        Assert.That(avatar.CharacterName, Is.EqualTo("Hero"));
        Assert.That((Image.Identify(avatar.Png).Width, Image.Identify(avatar.Png).Height), Is.EqualTo((128, 128)));
    }

    /// <summary>
    /// An account can't upload or remove the avatar of a character of another account, nor of a character which doesn't exist.
    /// </summary>
    [Test]
    public async Task CharacterOfAnotherAccountIsRefusedAsync()
    {
        var operations = this.CreateOperations(WebManager(WebsitePermissions.Avatar));
        await operations.UploadAsync("other", "Villain", CreatePng(), null, CancellationToken.None).ConfigureAwait(false);

        var foreign = await operations.UploadAsync("owner", "Villain", CreatePng(), null, CancellationToken.None).ConfigureAwait(false);
        var missing = await operations.UploadAsync("owner", "Nobody", CreatePng(), null, CancellationToken.None).ConfigureAwait(false);
        var unknownAccount = await operations.UploadAsync("nobody", "Hero", CreatePng(), null, CancellationToken.None).ConfigureAwait(false);
        var foreignDelete = await operations.DeleteOwnAsync("owner", "Villain", CancellationToken.None).ConfigureAwait(false);

        Assert.That(new[] { foreign.Status, missing.Status, unknownAccount.Status, foreignDelete.Status }, Is.All.EqualTo(AvatarUploadStatus.CharacterNotFound));
        Assert.That(await operations.ReadAsync("Hero", CancellationToken.None).ConfigureAwait(false), Is.Null);
        Assert.That(await operations.ReadAsync("Villain", CancellationToken.None).ConfigureAwait(false), Is.Not.Null);
    }

    /// <summary>
    /// A website key needs the avatar function, and an administration key can't upload either.
    /// </summary>
    [Test]
    public void KeyWithoutAvatarFunctionIsRefused()
    {
        foreach (var actor in new[] { WebManager(WebsitePermissions.Login), new AdminActor("admin-key", "admin", "api", [AdminRoles.Administrator]) })
        {
            var operations = this.CreateOperations(actor);
            var error = Assert.ThrowsAsync<AdminOperationException>(async () => await operations.UploadAsync("owner", "Hero", CreatePng(), null, CancellationToken.None).ConfigureAwait(false));
            Assert.That(error!.Kind, Is.EqualTo(AdminOperationErrorKind.Forbidden));
        }
    }

    /// <summary>
    /// An account may upload 10 avatars per hour.
    /// </summary>
    [Test]
    public async Task UploadsAreLimitedPerAccountAsync()
    {
        var throttle = new AvatarUploadThrottle();
        var operations = this.CreateOperations(WebManager(WebsitePermissions.Avatar), throttle);
        var png = CreatePng();

        for (var i = 0; i < AvatarUploadThrottle.MaximumUploads; i++)
        {
            Assert.That((await operations.UploadAsync("owner", "Hero", png, null, CancellationToken.None).ConfigureAwait(false)).Status, Is.EqualTo(AvatarUploadStatus.Saved));
        }

        var limited = await operations.UploadAsync("owner", "Hero", png, null, CancellationToken.None).ConfigureAwait(false);
        var otherAccount = await operations.UploadAsync("other", "Villain", png, null, CancellationToken.None).ConfigureAwait(false);

        Assert.That(limited.Status, Is.EqualTo(AvatarUploadStatus.RateLimited));
        Assert.That(otherAccount.Status, Is.EqualTo(AvatarUploadStatus.Saved));
        Assert.That(throttle.GetRetryAfter("owner", DateTime.UtcNow), Is.GreaterThan(TimeSpan.FromMinutes(59)));
        Assert.That(throttle.TryCount("owner", DateTime.UtcNow.AddHours(1).AddSeconds(1)), Is.True);
    }

    /// <summary>
    /// A player removes the avatar of their character, and an operator removes any avatar.
    /// </summary>
    [Test]
    public async Task AvatarsAreRemovedByPlayerAndOperatorAsync()
    {
        var website = this.CreateOperations(WebManager(WebsitePermissions.Avatar));
        var panel = this.CreateOperations(new AdminActor("operator", "operator", "panel", [AdminRoles.Operator]));
        await website.UploadAsync("owner", "Hero", CreatePng(), null, CancellationToken.None).ConfigureAwait(false);
        await website.UploadAsync("other", "Villain", CreatePng(), null, CancellationToken.None).ConfigureAwait(false);

        var deleted = await website.DeleteOwnAsync("owner", "Hero", CancellationToken.None).ConfigureAwait(false);
        var deletedAgain = await website.DeleteOwnAsync("owner", "Hero", CancellationToken.None).ConfigureAwait(false);
        var villainId = await this.GetCharacterIdAsync("Villain").ConfigureAwait(false);
        var editorView = await panel.ReadForEditorAsync(villainId, "Villain", CancellationToken.None).ConfigureAwait(false);
        var removed = await panel.RemoveAsync(villainId, "Villain", CancellationToken.None).ConfigureAwait(false);

        Assert.That(deleted.Status, Is.EqualTo(AvatarUploadStatus.Saved));
        Assert.That(deletedAgain.Status, Is.EqualTo(AvatarUploadStatus.NoAvatar));
        Assert.That(editorView, Is.Not.Null);
        Assert.That(removed, Is.True);
        Assert.That(await website.ReadAsync("Hero", CancellationToken.None).ConfigureAwait(false), Is.Null);
        Assert.That(await website.ReadAsync("Villain", CancellationToken.None).ConfigureAwait(false), Is.Null);
    }

    /// <summary>
    /// The website key can't remove avatars like an operator.
    /// </summary>
    [Test]
    public void WebsiteKeyCantRemoveLikeAnOperator()
    {
        var website = this.CreateOperations(WebManager(WebsitePermissions.Avatar));

        var error = Assert.ThrowsAsync<AdminOperationException>(async () => await website.RemoveAsync(Guid.NewGuid(), "Hero", CancellationToken.None).ConfigureAwait(false));
        Assert.That(error!.Kind, Is.EqualTo(AdminOperationErrorKind.Forbidden));
    }

    /// <summary>
    /// A name which doesn't exist, or is longer than any character name, has no avatar.
    /// </summary>
    [Test]
    public async Task UnknownNamesHaveNoAvatarAsync()
    {
        var operations = this.CreateOperations(WebManager(string.Empty));

        Assert.That(await operations.ReadAsync("Nobody", CancellationToken.None).ConfigureAwait(false), Is.Null);
        Assert.That(await operations.ReadAsync("Hero", CancellationToken.None).ConfigureAwait(false), Is.Null);
        Assert.That(await operations.ReadAsync(new string('a', 11), CancellationToken.None).ConfigureAwait(false), Is.Null);
        Assert.That(await operations.ReadAsync(" ", CancellationToken.None).ConfigureAwait(false), Is.Null);
    }

    private static AdminActor WebManager(string allowedFunctions)
        => new("website-key", "website", "api", [AdminRoles.WebManager]) { AllowedToolGroups = allowedFunctions };

    private static byte[] CreatePng()
    {
        using var image = new Image<Rgba32>(200, 150, Color.Orange.ToPixel<Rgba32>());
        using var stream = new MemoryStream();
        image.SaveAsPng(stream);
        return stream.ToArray();
    }

    private async Task<Guid> GetCharacterIdAsync(string name)
    {
        using var context = this._persistence.CreateNewPlayerContext(this._gameConfiguration);
        return (await context.FindCharacterByNameAsync(name).ConfigureAwait(false))!.Value.Id;
    }

    private AvatarOperations CreateOperations(AdminActor actor, AvatarUploadThrottle? throttle = null)
    {
        var configurations = new Mock<IDataSource<GameConfiguration>>();
        configurations.Setup(s => s.GetOwnerAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>())).ReturnsAsync(this._gameConfiguration);
        var executor = AdminOperationTestServices.CreateExecutor(actor.Frontend, actor: () => actor);
        return new AvatarOperations(this._persistence, configurations.Object, new AvatarStore(this._directory), throttle ?? new AvatarUploadThrottle(), NullLogger<AvatarOperations>.Instance, executor);
    }
}
