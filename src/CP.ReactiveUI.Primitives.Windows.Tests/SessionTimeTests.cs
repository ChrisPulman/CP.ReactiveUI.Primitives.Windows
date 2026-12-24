// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CP.ReactiveUI.Primitives.Windows.Integrations.Citrix.Structs;

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Verifies how the native times of a session are converted.</summary>
public sealed class SessionTimeTests
{
    /// <summary>The native value of January 1, 1970 in UTC.</summary>
    private const long UnixEpoch = 116_444_736_000_000_000L;

    /// <summary>The native value of the last moment of the year 9999.</summary>
    private const long LastFileTime = 2_650_467_743_999_999_999L;

    /// <summary>Verifies that a native time becomes a time in UTC.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task NativeTimeIsConvertedToUtcAsync()
    {
        var value = new SessionTime(UnixEpoch, UnixEpoch + TimeSpan.TicksPerDay, 1, LastFileTime, UnixEpoch + 1);

        await Assert.That(value.ConnectTime).IsEqualTo(DateTimeOffset.FromUnixTimeSeconds(0));
        await Assert.That(value.ConnectTime.Value.Offset).IsEqualTo(TimeSpan.Zero);
        await Assert.That(value.DisconnectTime).IsEqualTo(DateTimeOffset.FromUnixTimeSeconds(0).AddDays(1));
        await Assert.That(value.LastInputTime.Value.UtcDateTime).IsEqualTo(DateTime.FromFileTimeUtc(1));
        await Assert.That(value.LogonTime).IsEqualTo(DateTimeOffset.MaxValue);
        await Assert.That(value.CurrentTime).IsEqualTo(DateTimeOffset.FromUnixTimeSeconds(0).AddTicks(1));
    }

    /// <summary>Verifies that a native value that is not a time gives no time.</summary>
    /// <param name="fileTime">The native value.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(0L)]
    [Arguments(-1L)]
    [Arguments(LastFileTime + 1L)]
    [Arguments(long.MaxValue)]
    public async Task InvalidNativeTimeGivesNoTimeAsync(long fileTime)
    {
        var value = new SessionTime(fileTime, fileTime, fileTime, fileTime, fileTime);

        await Assert.That(value.ConnectTime).IsNull();
        await Assert.That(value.DisconnectTime).IsNull();
        await Assert.That(value.LastInputTime).IsNull();
        await Assert.That(value.LogonTime).IsNull();
        await Assert.That(value.CurrentTime).IsNull();
        await Assert.That(value.ToString()).IsEqualTo("||||");
    }
}
