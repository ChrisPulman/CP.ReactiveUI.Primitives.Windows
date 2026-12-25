// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_TEST_SHIM
using CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Controllers;
#else
using CP.ReactiveUI.Primitives.Windows.Desktop.Input.Controllers;
#endif

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Checks how often a game controller is read.</summary>
public sealed class GameControllerSamplerTests
{
    /// <summary>The time shortly before the next search, in milliseconds.</summary>
    private const int BeforeSearch = 1999;

    /// <summary>Checks that a connected controller is read each time, and a missing one every two seconds.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Capture_MissingController_IsReadEveryTwoSecondsAsync()
    {
        var clock = new ManualTimeProvider();
        var isConnected = false;
        var reads = 0;
        using var sampler = new GameControllerSampler(Read, clock);

        var missing = sampler.Capture();
        isConnected = true;
        clock.Advance(TimeSpan.FromMilliseconds(BeforeSearch));
        var waiting = sampler.Capture();
        await Assert.That(missing).IsEqualTo(default(GameControllerState));
        await Assert.That(waiting).IsEqualTo(default(GameControllerState));
        await Assert.That(reads).IsEqualTo(One);

        clock.Advance(TimeSpan.FromMilliseconds(One));
        await Assert.That(sampler.Capture().IsConnected).IsTrue();
        await Assert.That(sampler.Capture().IsConnected).IsTrue();
        await Assert.That(reads).IsEqualTo(Three);

        isConnected = false;
        await Assert.That(sampler.Capture().IsConnected).IsFalse();
        await Assert.That(sampler.Capture().IsConnected).IsFalse();
        await Assert.That(reads).IsEqualTo(Four);

        GameControllerState Read()
        {
            reads++;
            return new(isConnected, GameControllerButtons.None, 0D, 0D, default, default);
        }
    }
}
