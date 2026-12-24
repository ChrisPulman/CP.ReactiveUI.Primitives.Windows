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

/// <summary>Verifies how provider failures become result states.</summary>
public sealed class MonitoringResultTests
{
    /// <summary>Verifies a native failure keeps its message, and only the access denied error becomes a denial.</summary>
    /// <param name="error">The Windows error code.</param>
    /// <param name="expected">The expected status.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(5, MonitoringStatus.AccessDenied)]
    [Arguments(87, MonitoringStatus.Failed)]
    public async Task Capture_NativeFailure_ClassifiesErrorAsync(int error, MonitoringStatus expected)
    {
        var failure = new NativeWin32Exception(error);
        var result = MonitoringResult<string>.Capture(() => throw failure);

        await Assert.That(result.Status).IsEqualTo(expected);
        await Assert.That(result.IsAvailable).IsFalse();
        await Assert.That(result.Value).IsNull();
        await Assert.That(result.Error).IsEqualTo(failure.Message);
    }
}
