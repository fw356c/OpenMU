// <copyright file="AvatarUploadThrottle.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Web.AdminPanel.Operations.Avatars;

/// <summary>
/// Limits the uploads of avatars per account.
/// </summary>
/// <remarks>
/// An account may upload <see cref="MaximumUploads"/> avatars within <see cref="Window"/>, for all its characters
/// together. Decoding pictures costs memory and time of the server, and an avatar is published right away, so
/// a player shouldn't be able to flip through pictures. Removing an avatar isn't limited.
/// The state is kept in the memory of the process, like the <see cref="Website.WebsiteLoginThrottle"/>: it's lost on a restart.
/// </remarks>
public sealed class AvatarUploadThrottle
{
    /// <summary>
    /// The number of uploads per account within the <see cref="Window"/>.
    /// </summary>
    internal const int MaximumUploads = 10;

    /// <summary>
    /// The number of tracked accounts above which the expired entries are removed.
    /// </summary>
    private const int CleanupThreshold = 1000;

    private readonly Dictionary<string, Queue<DateTime>> _uploads = new(StringComparer.OrdinalIgnoreCase);

    private readonly System.Threading.Lock _lock = new();

    /// <summary>
    /// Gets the time span in which the uploads are counted.
    /// </summary>
    internal static TimeSpan Window { get; } = TimeSpan.FromHours(1);

    /// <summary>
    /// Counts an upload of the account, unless it reached the limit.
    /// </summary>
    /// <param name="loginName">The login name of the account.</param>
    /// <param name="utcNow">The current time, in UTC.</param>
    /// <returns><c>true</c>, if the account may upload; <c>false</c>, if it reached the limit.</returns>
    public bool TryCount(string loginName, DateTime utcNow)
    {
        lock (this._lock)
        {
            if (this._uploads.Count > CleanupThreshold)
            {
                foreach (var key in this._uploads.Where(entry => entry.Value.All(time => time <= utcNow - Window)).Select(entry => entry.Key).ToList())
                {
                    this._uploads.Remove(key);
                }
            }

            if (!this._uploads.TryGetValue(loginName, out var times))
            {
                times = new Queue<DateTime>();
                this._uploads[loginName] = times;
            }

            while (times.TryPeek(out var oldest) && oldest <= utcNow - Window)
            {
                times.Dequeue();
            }

            if (times.Count >= MaximumUploads)
            {
                return false;
            }

            times.Enqueue(utcNow);
            return true;
        }
    }

    /// <summary>
    /// Gets the time until the account may upload again.
    /// </summary>
    /// <param name="loginName">The login name of the account.</param>
    /// <param name="utcNow">The current time, in UTC.</param>
    /// <returns>The time until the oldest counted upload leaves the <see cref="Window"/>; <see cref="TimeSpan.Zero"/>, if it may upload now.</returns>
    public TimeSpan GetRetryAfter(string loginName, DateTime utcNow)
    {
        lock (this._lock)
        {
            if (!this._uploads.TryGetValue(loginName, out var times) || times.Count < MaximumUploads || !times.TryPeek(out var oldest))
            {
                return TimeSpan.Zero;
            }

            var retryAfter = oldest + Window - utcNow;
            return retryAfter > TimeSpan.Zero ? retryAfter : TimeSpan.Zero;
        }
    }
}
