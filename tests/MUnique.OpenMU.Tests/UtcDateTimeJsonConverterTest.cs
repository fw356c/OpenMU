// <copyright file="UtcDateTimeJsonConverterTest.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Tests;

using System.Text.Json;
using MUnique.OpenMU.Persistence.EntityFramework.Json;

/// <summary>
/// Tests for the <see cref="UtcDateTimeJsonConverter"/>.
/// </summary>
[TestFixture]
public class UtcDateTimeJsonConverterTest
{
    /// <summary>
    /// A timestamp is read in UTC, whatever the time zone of the database is.
    /// </summary>
    /// <param name="text">The timestamp in the format of postgres.</param>
    [TestCase("2026-12-29T22:26:19.5-03:00")]
    [TestCase("2026-12-30T01:26:19.5+00:00")]
    [TestCase("2026-12-30T06:56:19.5+05:30")]
    public void TimestampIsReadAsUtc(string text)
    {
        var options = new JsonSerializerOptions { Converters = { new UtcDateTimeJsonConverter() } };
        var value = JsonSerializer.Deserialize<DateTime?>($"\"{text}\"", options);
        Assert.That(value, Is.EqualTo(new DateTime(2026, 12, 30, 1, 26, 19, 500, DateTimeKind.Utc)));
        Assert.That(value!.Value.Kind, Is.EqualTo(DateTimeKind.Utc));
    }
}
