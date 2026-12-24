// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Messaging;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Messaging;
#endif

/// <summary>Owns one native registration. It is created, used, and disposed on the thread that delivers its events.</summary>
/// <typeparam name="T">The event type.</typeparam>
internal interface INativeEventSource<in T> : IDisposable
{
    /// <summary>Adapts the registration to an event before the observers get it, for example after the default device changed.</summary>
    /// <param name="value">The event.</param>
    void Prepare(T value);
}
