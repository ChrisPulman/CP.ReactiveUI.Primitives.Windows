// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace CP.ReactiveUI.Primitives.Windows.Tests.NativeAot;

/// <summary>Checks results for the features of all <c>AotChecks</c> classes.</summary>
internal static class AotAssert
{
    /// <summary>The time allowed for an operating-system notification.</summary>
    internal static readonly TimeSpan NotificationTimeout = TimeSpan.FromSeconds(10);

    /// <summary>Returns a value after checking that it is not zero.</summary>
    /// <param name="value">The value to check.</param>
    /// <returns>The value.</returns>
    /// <exception cref="InvalidOperationException">The value is zero.</exception>
    internal static ulong Positive(ulong value) => value != 0 ? value : throw new InvalidOperationException("The value is zero.");

    /// <summary>Returns a value after checking that it is the expected value.</summary>
    /// <param name="expected">The expected value.</param>
    /// <param name="actual">The actual value.</param>
    /// <returns>The value.</returns>
    /// <exception cref="InvalidOperationException">The value differs.</exception>
    internal static string Expect(string expected, string actual) =>
        string.Equals(expected, actual, StringComparison.Ordinal) ? actual : throw new InvalidOperationException($"Expected '{expected}' but got '{actual}'.");

    /// <summary>Waits for a notification.</summary>
    /// <param name="signal">The event that the notification sets.</param>
    /// <param name="notification">The name of the notification for the exception.</param>
    /// <exception cref="TimeoutException">The notification did not arrive in time.</exception>
    internal static void Wait(ManualResetEventSlim signal, string notification)
    {
        if (!signal.Wait(NotificationTimeout))
        {
            throw new TimeoutException($"No notification arrived: {notification}.");
        }
    }
}
