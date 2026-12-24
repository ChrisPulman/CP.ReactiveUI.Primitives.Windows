// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring;
#endif

/// <summary>Provides the native calls that open, collect, read, and close a PDH query.</summary>
internal interface IPerformanceCounterApi
{
    /// <summary>Opens a query for real-time data.</summary>
    /// <param name="query">Receives the query, which <see cref="CloseQuery"/> releases.</param>
    /// <returns>The PDH status.</returns>
    uint OpenQuery(out IntPtr query);

    /// <summary>Adds a counter to a query.</summary>
    /// <param name="query">The query.</param>
    /// <param name="path">The English counter path.</param>
    /// <param name="counter">Receives the counter, which the query owns.</param>
    /// <returns>The PDH status.</returns>
    uint AddCounter(SafeHandle query, string path, out IntPtr counter);

    /// <summary>Collects a sample of every counter in a query.</summary>
    /// <param name="query">The query.</param>
    /// <returns>The PDH status.</returns>
    uint Collect(SafeHandle query);

    /// <summary>Formats the value of a counter with one instance.</summary>
    /// <param name="counter">The counter.</param>
    /// <param name="format">The PDH value format.</param>
    /// <param name="value">The destination for the counter status and value.</param>
    /// <returns>The PDH status.</returns>
    uint ReadValue(IntPtr counter, uint format, IntPtr value);

    /// <summary>Formats the values of a wildcard counter.</summary>
    /// <param name="counter">The counter.</param>
    /// <param name="format">The PDH value format.</param>
    /// <param name="size">The buffer size, and receives the required size.</param>
    /// <param name="count">Receives the number of instances.</param>
    /// <param name="items">The destination for the names, statuses, and values, or zero to read the required size.</param>
    /// <returns>The PDH status.</returns>
    uint ReadArray(IntPtr counter, uint format, ref uint size, out uint count, IntPtr items);

    /// <summary>Closes a query and its counters.</summary>
    /// <param name="query">The query.</param>
    /// <returns>The PDH status.</returns>
    uint CloseQuery(IntPtr query);
}
