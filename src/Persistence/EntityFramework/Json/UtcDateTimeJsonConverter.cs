// <copyright file="UtcDateTimeJsonConverter.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.EntityFramework.Json;

using System.Text.Json;
using System.Text.Json.Serialization;

/// <summary>
/// This converter reads a postgres timestamp with time zone as a <see cref="DateTime"/> in UTC.
/// Postgres writes it with the offset of its own time zone, e.g. "2026-12-29T22:26:19-03:00", which the default
/// converter turns into a local time. All timestamps of the data model are UTC: a local one is hours off when it's
/// compared, and saving it again, e.g. when the end of a VIP status is extended, is rejected by the database.
/// </summary>
public class UtcDateTimeJsonConverter : JsonConverter<DateTime>
{
    /// <inheritdoc />
    public override DateTime Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        var value = reader.GetDateTime();
        return value.Kind == DateTimeKind.Local ? value.ToUniversalTime() : value;
    }

    /// <inheritdoc />
    public override void Write(Utf8JsonWriter writer, DateTime value, JsonSerializerOptions options)
    {
        writer.WriteStringValue(value);
    }
}
