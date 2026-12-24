// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring;
#endif

/// <summary>Reads detached rows from a running WMI query.</summary>
internal interface IWmiReader : IDisposable
{
    /// <summary>Waits for the next row.</summary>
    /// <param name="timeout">The longest time to wait.</param>
    /// <returns>The row, or the reason no row was read.</returns>
    WmiRead Read(TimeSpan timeout);
}
