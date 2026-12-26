// <copyright file="AvatarOperations.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Web.AdminPanel.Operations.Avatars;

using System.Threading;
using Microsoft.Extensions.Logging;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.Persistence;
using MUnique.OpenMU.Persistence.AdminAuth;
using MUnique.OpenMU.Web.AdminPanel.Auth;

/// <summary>
/// The avatars of the characters: pictures which the players upload on the website, which are published right away,
/// and which the website and the game client show by the name of the character.
/// </summary>
/// <remarks>
/// The website uploads and removes the avatars with a key of the <see cref="AdminRoles.WebManager"/> role and the function
/// <see cref="WebsitePermissions.Avatar"/>, for the account which is logged in on the website. Like a login ticket,
/// the server trusts the website to have checked the login: the key itself is the proof, and the character must belong to
/// the named account. There is no approval: an operator removes an unwanted avatar in the editor of the character.
/// </remarks>
/// <param name="persistence">The persistence context provider.</param>
/// <param name="configurations">The configuration data source.</param>
/// <param name="store">The files of the avatars.</param>
/// <param name="throttle">The limit of the uploads per account.</param>
/// <param name="logger">The logger.</param>
/// <param name="executor">The authorization and audit service.</param>
public sealed class AvatarOperations(
    IPersistenceContextProvider persistence,
    IDataSource<GameConfiguration> configurations,
    AvatarStore store,
    AvatarUploadThrottle throttle,
    ILogger<AvatarOperations> logger,
    AdminOperationExecutor executor)
{
    /// <summary>
    /// The operation name of the removal of an avatar in the admin panel, as it's recorded in the audit history.
    /// </summary>
    internal const string RemoveOperation = "avatars_remove";

    /// <summary>
    /// The maximum length of a character name which is looked up.
    /// </summary>
    /// <remarks>
    /// The packets of the game client carry at most 10 characters of a name, so no character can have a longer one,
    /// whatever <see cref="GameConfiguration.CharacterNameRegex"/> allows. Longer names are not even looked up.
    /// </remarks>
    internal const int MaximumNameLength = 10;

    /// <summary>
    /// Reads the avatar of a character by its name, for everybody: the website and the game client show it.
    /// </summary>
    /// <param name="characterName">The name of the character; the case doesn't matter.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The avatar; <c>null</c>, if the character doesn't exist or has no avatar.</returns>
    /// <remarks>
    /// It needs no authentication, because the name of a character is public anyway: the answer is the same for a
    /// character without an avatar and a name which doesn't exist, and it never tells anything about the account.
    /// The character of a name is cached for <see cref="AvatarStore.CacheDuration"/>.
    /// </remarks>
    [NotExposedToAgents("Public picture for websites and game clients, read without authentication.")]
    public async ValueTask<AvatarFile?> ReadAsync(string characterName, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(characterName) || characterName.Length > MaximumNameLength)
        {
            return null;
        }

        var utcNow = DateTime.UtcNow;
        if (!store.TryGetCachedCharacter(characterName, utcNow, out var character))
        {
            using (var context = await this.CreateContextAsync(cancellationToken).ConfigureAwait(false))
            {
                character = await context.FindCharacterByNameAsync(characterName, cancellationToken).ConfigureAwait(false);
            }

            store.CacheCharacter(characterName, character, utcNow);
        }

        return character is { } found
            ? await store.ReadAsync(found.Id, found.Name, cancellationToken).ConfigureAwait(false)
            : null;
    }

    /// <summary>
    /// Uploads the avatar of a character of an account, which replaces its previous avatar right away.
    /// </summary>
    /// <param name="loginName">The login name of the account which is logged in on the website.</param>
    /// <param name="characterName">The name of a character of the account; the case doesn't matter.</param>
    /// <param name="data">The uploaded PNG, JPEG or WebP picture, up to <see cref="AvatarImage.MaximumUploadBytes"/>.</param>
    /// <param name="crop">The square to cut out of the picture; <c>null</c> for the largest square around its centre.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The result, with the stored name and the entity tag of the new avatar when it was saved.</returns>
    /// <exception cref="AdminOperationException">With <see cref="AdminOperationErrorKind.InvalidInput"/>, if the picture can't be used, see <see cref="AvatarImage.ProcessAsync"/>.</exception>
    /// <remarks>
    /// Each upload is audited with the name of the key, the account, the character and the size of the file, but without the picture.
    /// An account may upload <see cref="AvatarUploadThrottle.MaximumUploads"/> avatars per hour, see <see cref="AvatarUploadThrottle"/>.
    /// </remarks>
    [AdminOperation("WebManager", ReadOnly = false)]
    [NotExposedToAgents("Players upload their own pictures on websites; agents don't handle player pictures.")]
    public async ValueTask<AvatarChange> UploadAsync(string loginName, string characterName, ReadOnlyMemory<byte> data, AvatarCrop? crop, CancellationToken cancellationToken)
    {
        return await executor.ExecuteAsync(
            AdminRoles.WebManager,
            WebsitePermissions.Avatar,
            new { loginName, characterName, bytes = data.Length, crop = crop?.ToString() },
            async _ =>
            {
                if (await this.FindCharacterOfAccountAsync(loginName, characterName, cancellationToken).ConfigureAwait(false) is not { } character)
                {
                    return new AvatarChange(AvatarUploadStatus.CharacterNotFound, null, null);
                }

                if (!throttle.TryCount(loginName, DateTime.UtcNow))
                {
                    return new AvatarChange(AvatarUploadStatus.RateLimited, character.Name, null);
                }

                var png = await AvatarImage.ProcessAsync(data, crop, cancellationToken).ConfigureAwait(false);
                await store.SaveAsync(character.Id, png, cancellationToken).ConfigureAwait(false);
                store.ForgetCharacter(characterName);
                var saved = await store.ReadAsync(character.Id, character.Name, cancellationToken).ConfigureAwait(false);
                logger.LogInformation("Account {LoginName} uploaded an avatar for character {CharacterName}.", loginName, character.Name);
                return new AvatarChange(AvatarUploadStatus.Saved, character.Name, saved?.ETag);
            },
            cancellationToken,
            change => change.Status == AvatarUploadStatus.Saved).ConfigureAwait(false);
    }

    /// <summary>
    /// Removes the avatar of a character of an account, on the request of its player.
    /// </summary>
    /// <param name="loginName">The login name of the account which is logged in on the website.</param>
    /// <param name="characterName">The name of a character of the account; the case doesn't matter.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The result.</returns>
    [AdminOperation("WebManager", ReadOnly = false)]
    [NotExposedToAgents("Players remove their own pictures on websites; agents don't handle player pictures.")]
    public async ValueTask<AvatarChange> DeleteOwnAsync(string loginName, string characterName, CancellationToken cancellationToken)
    {
        return await executor.ExecuteAsync(
            AdminRoles.WebManager,
            WebsitePermissions.Avatar,
            new { loginName, characterName },
            async _ =>
            {
                if (await this.FindCharacterOfAccountAsync(loginName, characterName, cancellationToken).ConfigureAwait(false) is not { } character)
                {
                    return new AvatarChange(AvatarUploadStatus.CharacterNotFound, null, null);
                }

                return store.Delete(character.Id)
                    ? new AvatarChange(AvatarUploadStatus.Saved, character.Name, null)
                    : new AvatarChange(AvatarUploadStatus.NoAvatar, character.Name, null);
            },
            cancellationToken,
            change => change.Status == AvatarUploadStatus.Saved).ConfigureAwait(false);
    }

    /// <summary>
    /// Reads the avatar of a character for the editor of the admin panel.
    /// </summary>
    /// <param name="characterId">The identifier of the character.</param>
    /// <param name="characterName">The name of the character.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The avatar; <c>null</c>, if the character has none.</returns>
    [AdminOperation(AdminRole.Viewer)]
    [NotExposedToAgents("A picture, which an operator looks at in the editor of the character.")]
    public async ValueTask<AvatarFile?> ReadForEditorAsync(Guid characterId, string characterName, CancellationToken cancellationToken)
    {
        await executor.RequireAsync(AdminRoles.Viewer, cancellationToken).ConfigureAwait(false);
        return await store.ReadAsync(characterId, characterName, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// Removes the avatar of a character, e.g. because the picture isn't acceptable. The player may upload another one.
    /// </summary>
    /// <param name="characterId">The identifier of the character.</param>
    /// <param name="characterName">The name of the character, for the audit history.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns><c>true</c>, if the character had an avatar.</returns>
    [AdminOperation(AdminRole.Operator, ReadOnly = false)]
    [NotExposedToAgents("Moderation of a picture, which an operator decides looking at it in the editor of the character.")]
    public async ValueTask<bool> RemoveAsync(Guid characterId, string characterName, CancellationToken cancellationToken)
    {
        return await executor.ExecuteAsync(
            AdminRoles.Operator,
            RemoveOperation,
            new { characterId, characterName },
            _ =>
            {
                var removed = store.Delete(characterId);
                if (removed)
                {
                    logger.LogInformation("The avatar of character {CharacterName} was removed in the admin panel.", characterName);
                }

                return ValueTask.FromResult(removed);
            },
            cancellationToken).ConfigureAwait(false);
    }

    private async ValueTask<(Guid Id, string Name)?> FindCharacterOfAccountAsync(string loginName, string characterName, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(loginName) || string.IsNullOrWhiteSpace(characterName) || characterName.Length > MaximumNameLength)
        {
            return null;
        }

        using var context = await this.CreateContextAsync(cancellationToken).ConfigureAwait(false);
        if (await context.GetAccountByLoginNameAsync(loginName, cancellationToken).ConfigureAwait(false) is not { IsTemplate: false } account)
        {
            return null;
        }

        var characters = account.Characters
            .Where(character => string.Equals(character.Name, characterName, StringComparison.OrdinalIgnoreCase))
            .ToList();
        var match = characters.FirstOrDefault(character => character.Name == characterName) ?? characters.FirstOrDefault();
        return match is null ? null : (match.GetId(), match.Name);
    }

    private async ValueTask<IPlayerContext> CreateContextAsync(CancellationToken cancellationToken)
    {
        var gameConfiguration = await configurations.GetOwnerAsync(Guid.Empty, cancellationToken).ConfigureAwait(false);
        return persistence.CreateNewPlayerContext(gameConfiguration);
    }
}
