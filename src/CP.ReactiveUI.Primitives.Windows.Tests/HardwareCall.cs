// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Runs real calls whose result depends on the hardware and the services of the computer.</summary>
internal static class HardwareCall
{
    /// <summary>Runs a call. A failure is written to the test output, because it shows how a computer without the hardware answers.</summary>
    /// <typeparam name="T">The result type.</typeparam>
    /// <param name="call">The call.</param>
    /// <returns>The result and no error, or no result and the Windows error.</returns>
    internal static (T? Value, NativeWin32Exception? Error) Try<T>(Func<T> call)
    {
        try
        {
            return (call(), null);
        }
        catch (NativeWin32Exception error)
        {
            TestLogging.Write($"{call.Method.Name}: {error.NativeErrorCode} {error.Message}");
            return (default, error);
        }
    }
}
