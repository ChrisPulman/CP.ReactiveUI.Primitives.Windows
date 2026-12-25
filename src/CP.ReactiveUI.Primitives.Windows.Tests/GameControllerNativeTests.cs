// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Checks the XInput functions of Windows.</summary>
public sealed class GameControllerNativeTests
{
    /// <summary>The result ERROR_DEVICE_NOT_CONNECTED of Windows.</summary>
    private const uint NotConnected = 1167U;

    /// <summary>Checks that each function accepts a controller, reports that it is missing, or that this Windows has no XInput 1.4.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task EachFunction_ReportsTheConnectionAsync()
    {
        const uint Controller = 3U;

        await Assert.That(IsExpected(static () => GameControllerNative.GetState(Controller).Error)).IsTrue();
        await Assert.That(IsExpected(static () => GameControllerNative.SetState(Controller, default))).IsTrue();
        await Assert.That(IsExpected(static () => GameControllerNative.GetBattery(Controller).Error)).IsTrue();
    }

    /// <summary>Calls a function.</summary>
    /// <param name="call">The function.</param>
    /// <returns>Whether the result is documented.</returns>
    private static bool IsExpected(Func<uint> call)
    {
        try
        {
            return call() is 0U or NotConnected;
        }
        catch (DllNotFoundException)
        {
            return true;
        }
    }
}
