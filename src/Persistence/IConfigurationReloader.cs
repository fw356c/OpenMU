// <copyright file="IConfigurationReloader.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence;

using System.Threading;

/// <summary>
/// Reads parts of the configuration again from the database into the configuration the running servers use,
/// without a restart, e.g. after they were changed directly in the database.
/// </summary>
public interface IConfigurationReloader
{
    /// <summary>
    /// Reads the configuration of the scope again from the database.
    /// </summary>
    /// <param name="scope">The scope.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The number of reloaded configuration objects, e.g. stores.</returns>
    ValueTask<int> ReloadAsync(ConfigurationReloadScope scope, CancellationToken cancellationToken = default);
}
