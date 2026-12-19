// <copyright file="PlainConfigurationReferenceHandler.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Updates;

using System.Text.Json.Serialization;

/// <summary>
/// A reference handler for plugin configurations which don't refer to other data, e.g. the one of the roulette:
/// it reads and writes the reference metadata ($id, $values) like the <see cref="ByDataSourceReferenceHandler"/> of
/// the server, without a data source to resolve references.
/// </summary>
public sealed class PlainConfigurationReferenceHandler : ReferenceHandler
{
    /// <summary>
    /// Gets the instance.
    /// </summary>
    public static PlainConfigurationReferenceHandler Instance { get; } = new();

    /// <inheritdoc />
    public override ReferenceResolver CreateResolver() => new Resolver();

    private sealed class Resolver : ReferenceResolver
    {
        public override void AddReference(string referenceId, object value)
        {
            // Nothing refers to the objects of such a configuration.
        }

        public override string GetReference(object value, out bool alreadyExists)
        {
            alreadyExists = false;
            return string.Empty;
        }

        public override object ResolveReference(string referenceId)
            => throw new KeyNotFoundException($"The configuration refers to {referenceId}, which this handler can't resolve.");
    }
}
