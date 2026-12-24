// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Writes the diagnostics of the library and the tests to the test output.</summary>
internal static class TestLogging
{
    /// <summary>The writer that receives the test output.</summary>
    private static readonly TextWriter Output = Console.Out;

    /// <summary>Connects the library diagnostics to the test output, at every level.</summary>
    internal static void UseConsoleLogger() =>
        WindowsLogging.LoggerFactory = new RecordingLoggerFactory(Write);

    /// <summary>Writes a value to the test output.</summary>
    /// <param name="value">The value to write.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static void Write(object value) => Output.WriteLine(value);

    /// <summary>Writes a formatted message to the test output.</summary>
    /// <param name="format">The composite format string.</param>
    /// <param name="arguments">The values to format.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static void Write(string format, params object[] arguments) => Output.WriteLine(format, arguments);
}
