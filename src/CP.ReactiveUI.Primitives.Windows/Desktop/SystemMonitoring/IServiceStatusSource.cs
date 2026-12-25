// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring;
#endif

/// <summary>Reads the status of one service, and reports that it changed.</summary>
internal interface IServiceStatusSource : IDisposable
{
    /// <summary>Reads the current status.</summary>
    /// <returns>The status.</returns>
    ServiceStatus Query();

    /// <summary>Starts the change notifications. Do not dispose the source before this method returned.</summary>
    /// <param name="changed">Receives the SERVICE_NOTIFY mask on a thread of Windows. It must not block or throw.</param>
    void Start(Action<uint> changed);
}
