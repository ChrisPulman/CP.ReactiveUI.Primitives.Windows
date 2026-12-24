// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring;
#endif

/// <summary>Delivers new events. Dispose it only after <see cref="Start"/> returned.</summary>
internal interface IEventLogItemWatcher : IDisposable
{
    /// <summary>Starts the delivery. It can deliver events before it returns.</summary>
    void Start();
}
