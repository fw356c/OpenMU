// <copyright file="AvatarStore.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Web.AdminPanel.Operations.Avatars;

using System.Collections.Concurrent;
using System.IO;
using System.Security.Cryptography;
using System.Threading;

/// <summary>
/// Keeps the avatars of the characters as files, one PNG per character, named after the identifier of the character.
/// </summary>
/// <remarks>
/// The avatars are files, not data of the character in the database: the game server loads the characters often and
/// completely (the ranking of the website reads all of them), and it should not carry pictures around which only the
/// website and the client show. A file belongs to the identifier of a character, so it follows a renamed character,
/// and a new character which gets the name of a deleted one doesn't get its avatar.
/// The directory is configured with <c>AdminPanel:Avatars:Path</c> (default: <c>avatars</c> in the working directory);
/// the container of the season 2 server keeps it in a volume, and its daily backup includes it.
/// It also caches the identifiers of the character names which were asked for recently, because the avatars are read
/// by name, by every visitor of the website and every game client, without authentication.
/// </remarks>
public sealed class AvatarStore
{
    /// <summary>
    /// The configuration key of the directory.
    /// </summary>
    public const string PathConfigurationKey = "AdminPanel:Avatars:Path";

    /// <summary>
    /// The number of cached names above which the cache is cleared, so that asking for random names can't fill the memory.
    /// </summary>
    private const int MaximumCachedNames = 10_000;

    private readonly ConcurrentDictionary<string, CachedCharacter> _characters = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Initializes a new instance of the <see cref="AvatarStore"/> class.
    /// </summary>
    /// <param name="directoryPath">The directory of the avatars; relative paths start at the working directory.</param>
    public AvatarStore(string directoryPath)
    {
        this.DirectoryPath = Path.GetFullPath(directoryPath);
    }

    /// <summary>
    /// Gets the full path of the directory of the avatars.
    /// </summary>
    public string DirectoryPath { get; }

    /// <summary>
    /// Gets the time for which a looked up character name is cached.
    /// </summary>
    internal static TimeSpan CacheDuration { get; } = TimeSpan.FromMinutes(5);

    /// <summary>
    /// Reads the avatar of a character.
    /// </summary>
    /// <param name="characterId">The identifier of the character.</param>
    /// <param name="characterName">The name of the character.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The avatar; <c>null</c>, if the character has none.</returns>
    public async ValueTask<AvatarFile?> ReadAsync(Guid characterId, string characterName, CancellationToken cancellationToken)
    {
        var path = this.GetPath(characterId);
        byte[] png;
        DateTime updatedAt;
        try
        {
            png = await File.ReadAllBytesAsync(path, cancellationToken).ConfigureAwait(false);
            updatedAt = File.GetLastWriteTimeUtc(path);
        }
        catch (Exception ex) when (ex is FileNotFoundException or DirectoryNotFoundException)
        {
            return null;
        }

        return new AvatarFile(characterName, png, GetETag(png), updatedAt);
    }

    /// <summary>
    /// Gets whether a character has an avatar.
    /// </summary>
    /// <param name="characterId">The identifier of the character.</param>
    /// <returns><c>true</c>, if the character has an avatar.</returns>
    public bool Exists(Guid characterId) => File.Exists(this.GetPath(characterId));

    /// <summary>
    /// Saves the avatar of a character, replacing the previous one.
    /// </summary>
    /// <param name="characterId">The identifier of the character.</param>
    /// <param name="png">The processed PNG, see <see cref="AvatarImage.ProcessAsync"/>.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The task.</returns>
    /// <remarks>The file is written next to its place first and then moved there, so that a reader never gets half of it.</remarks>
    public async ValueTask SaveAsync(Guid characterId, byte[] png, CancellationToken cancellationToken)
    {
        Directory.CreateDirectory(this.DirectoryPath);
        var path = this.GetPath(characterId);
        var temporaryPath = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            await File.WriteAllBytesAsync(temporaryPath, png, cancellationToken).ConfigureAwait(false);
            File.Move(temporaryPath, path, overwrite: true);
        }
        finally
        {
            File.Delete(temporaryPath);
        }
    }

    /// <summary>
    /// Deletes the avatar of a character.
    /// </summary>
    /// <param name="characterId">The identifier of the character.</param>
    /// <returns><c>true</c>, if the character had an avatar.</returns>
    public bool Delete(Guid characterId)
    {
        var path = this.GetPath(characterId);
        if (!File.Exists(path))
        {
            return false;
        }

        File.Delete(path);
        return true;
    }

    /// <summary>
    /// Gets a cached character of a name.
    /// </summary>
    /// <param name="characterName">The name which was asked for.</param>
    /// <param name="utcNow">The current time (UTC).</param>
    /// <param name="character">The identifier and the stored name of the character; <c>null</c>, if no character has this name.</param>
    /// <returns><c>true</c>, if the name is cached.</returns>
    internal bool TryGetCachedCharacter(string characterName, DateTime utcNow, out (Guid Id, string Name)? character)
    {
        if (this._characters.TryGetValue(characterName, out var cached) && cached.ExpiresAt > utcNow)
        {
            character = cached.Character;
            return true;
        }

        character = null;
        return false;
    }

    /// <summary>
    /// Caches the character of a name.
    /// </summary>
    /// <param name="characterName">The name which was asked for.</param>
    /// <param name="character">The identifier and the stored name of the character; <c>null</c>, if no character has this name.</param>
    /// <param name="utcNow">The current time (UTC).</param>
    internal void CacheCharacter(string characterName, (Guid Id, string Name)? character, DateTime utcNow)
    {
        if (this._characters.Count >= MaximumCachedNames)
        {
            this._characters.Clear();
        }

        this._characters[characterName] = new CachedCharacter(character, utcNow + CacheDuration);
    }

    /// <summary>
    /// Removes a name from the cache, e.g. after an upload for a character which didn't exist when it was cached.
    /// </summary>
    /// <param name="characterName">The name.</param>
    internal void ForgetCharacter(string characterName) => this._characters.TryRemove(characterName, out _);

    /// <summary>
    /// Gets the entity tag of an avatar: the first 128 bits of its SHA-256 hash, in hexadecimal digits.
    /// </summary>
    /// <param name="png">The PNG of the avatar.</param>
    /// <returns>The entity tag, without quotes.</returns>
    private static string GetETag(byte[] png) => Convert.ToHexStringLower(SHA256.HashData(png), 0, 16);

    private string GetPath(Guid characterId) => Path.Combine(this.DirectoryPath, characterId.ToString("N") + ".png");

    private readonly record struct CachedCharacter((Guid Id, string Name)? Character, DateTime ExpiresAt);
}
