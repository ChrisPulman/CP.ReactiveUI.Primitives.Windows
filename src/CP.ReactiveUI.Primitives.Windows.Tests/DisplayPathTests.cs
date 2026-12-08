// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#if REACTIVE_TEST_SHIM
using DisplayPath = CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Display.DisplayPath;
using DisplayRotation = CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Display.DisplayRotation;
using WindowsDisplayPaths = CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Display.WindowsDisplayPaths;
#else
using DisplayPath = CP.ReactiveUI.Primitives.Windows.Desktop.Display.DisplayPath;
using DisplayRotation = CP.ReactiveUI.Primitives.Windows.Desktop.Display.DisplayRotation;
using WindowsDisplayPaths = CP.ReactiveUI.Primitives.Windows.Desktop.Display.WindowsDisplayPaths;
#endif

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Verifies display path enumeration status handling and exact connection data.</summary>
public sealed class DisplayPathTests
{
    /// <summary>The native insufficient-buffer status.</summary>
    private const int InsufficientBuffer = 122;

    /// <summary>The native access-denied status.</summary>
    private const int AccessDenied = 5;

    /// <summary>The expected successful query attempt count.</summary>
    private const int SuccessfulAttemptCount = 2;

    /// <summary>The maximum retry count.</summary>
    private const int MaximumAttemptCount = 3;

    /// <summary>The second mirrored target identifier.</summary>
    private const uint SecondTargetId = 2U;

    /// <summary>The shared adapter identifier.</summary>
    private const long AdapterId = 10;

    /// <summary>The exact test refresh rate numerator.</summary>
    private const uint RefreshNumerator = 60_000U;

    /// <summary>The exact test refresh rate denominator.</summary>
    private const uint RefreshDenominator = 1_001U;

    /// <summary>Verifies the retry keeps every mirrored target and the exact rational refresh rate.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task Capture_RetriesAndPreservesMirroredConnectionsAsync()
    {
        var calls = 0;
        var first = CreatePath(1);
        var second = CreatePath(SecondTargetId);
        IReadOnlyList<DisplayPath> paths = [first, second];
        var result = WindowsDisplayPaths.Capture(() =>
        {
            calls++;
            return calls == 1 ? (InsufficientBuffer, []) : (0, paths);
        });

        await Assert.That(calls).IsEqualTo(SuccessfulAttemptCount);
        await Assert.That(result.Count).IsEqualTo(SuccessfulAttemptCount);
        await Assert.That(result[0].SourceId).IsEqualTo(result[1].SourceId);
        await Assert.That(result[0].TargetId).IsEqualTo(1U);
        await Assert.That(result[1].TargetId).IsEqualTo(SecondTargetId);
        await Assert.That(result[0].RefreshRateNumerator).IsEqualTo(RefreshNumerator);
        await Assert.That(result[0].RefreshRateDenominator).IsEqualTo(RefreshDenominator);
        await Assert.That(result[0].Rotation).IsEqualTo(DisplayRotation.Rotate90);
        await Assert.That(result[0].OutputTechnology).IsEqualTo(-1);
    }

    /// <summary>Verifies a failure is explicit and retains the Windows error code.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task Capture_ReportsNativeFailureAsync()
    {
        Win32Exception failure = null;
        try
        {
            _ = WindowsDisplayPaths.Capture(static () => (AccessDenied, []));
        }
        catch (Win32Exception error)
        {
            failure = error;
        }

        await Assert.That(failure).IsNotNull();
        await Assert.That(failure.NativeErrorCode).IsEqualTo(AccessDenied);
    }

    /// <summary>Verifies continuously changing topology stops after three attempts.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task Capture_BoundsRetriesAsync()
    {
        var calls = 0;
        Win32Exception failure = null;
        try
        {
            _ = WindowsDisplayPaths.Capture(() =>
            {
                calls++;
                return (InsufficientBuffer, []);
            });
        }
        catch (Win32Exception error)
        {
            failure = error;
        }

        await Assert.That(calls).IsEqualTo(MaximumAttemptCount);
        await Assert.That(failure).IsNotNull();
        await Assert.That(failure.NativeErrorCode).IsEqualTo(InsufficientBuffer);
    }

    /// <summary>Verifies successful empty snapshots remain successful.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task Capture_ReturnsEmptySnapshotAsync()
    {
        var result = WindowsDisplayPaths.Capture(static () => (0, []));
        await Assert.That(result.Count).IsEqualTo(0);
    }

    /// <summary>Creates a mirrored target with an exact refresh rate.</summary>
    /// <param name="targetId">The target identifier.</param>
    /// <returns>The managed path.</returns>
    private static DisplayPath CreatePath(uint targetId) =>
        new(AdapterId, 0, AdapterId, targetId, "DISPLAY1", "Sample monitor", "device", RefreshNumerator, RefreshDenominator, DisplayRotation.Rotate90, -1);
}
