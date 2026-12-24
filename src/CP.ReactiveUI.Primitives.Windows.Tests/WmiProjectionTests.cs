// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
#if REACTIVE_TEST_SHIM
using CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring;
#else
using CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring;
#endif

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Verifies CIM dates and object paths.</summary>
public sealed class WmiProjectionTests
{
    /// <summary>Verifies complete and partly specified dates keep their instant.</summary>
    /// <param name="value">The CIM datetime.</param>
    /// <param name="expected">The expected instant.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments("20260131235959.123456+060", "2026-01-31T22:59:59.1234560Z")]
    [Arguments("20260131235959.123456-330", "2026-02-01T05:29:59.1234560Z")]
    [Arguments("20200229000000.000000+000", "2020-02-29T00:00:00.0000000Z")]
    [Arguments("2020****00****.******+000", "2020-01-01T00:00:00.0000000Z")]
    public async Task Date_ValidValue_KeepsInstantAsync(string value, string expected)
    {
        var date = WmiProjection.Date(value);
        await Assert.That(date).IsNotNull();
        await Assert.That(date!.Value.UtcDateTime.ToString("O", CultureInfo.InvariantCulture)).IsEqualTo(expected);
        await Assert.That(date.Value.Offset).IsEqualTo(TimeZoneInfo.Local.GetUtcOffset(date.Value));
    }

    /// <summary>Verifies an unspecified offset means local time.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task Date_UnspecifiedOffset_IsLocalAsync()
    {
        var expected = new DateTime(2026, 6, 1, 12, 0, 0, DateTimeKind.Local);
        await Assert.That(WmiProjection.Date("20260601120000.000000+***")).IsEqualTo(new DateTimeOffset(expected));
    }

    /// <summary>Verifies missing, malformed, and out of range dates are null.</summary>
    /// <param name="value">The value.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(null)]
    [Arguments("")]
    [Arguments("20260131")]
    [Arguments("20261331000000.000000+000")]
    [Arguments("**************.******+000")]
    [Arguments("20260131000000.000000:000")]
    [Arguments("20260131000000.000000+0x1")]
    [Arguments("20260131000000.000000+999")]
    public async Task Date_InvalidValue_IsNullAsync(string? value) =>
        await Assert.That(WmiProjection.Date(value)).IsNull();

    /// <summary>Verifies a key cannot change the object path.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ObjectPath_QuotesAndBackslashes_EscapesKeyAsync() =>
        await Assert.That(WmiProjection.ObjectPath("Fixture", "Key", "a\\b\"c")).IsEqualTo("Fixture.Key=\"a\\\\b\\\"c\"");
}
