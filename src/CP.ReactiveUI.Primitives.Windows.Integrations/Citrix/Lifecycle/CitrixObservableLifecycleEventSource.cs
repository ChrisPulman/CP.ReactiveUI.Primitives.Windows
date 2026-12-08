// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;

namespace CP.ReactiveUI.Primitives.Windows.Integrations.Citrix.Lifecycle;

/// <summary>Adapts an existing observable sequence into a Citrix lifecycle event source.</summary>
[System.Diagnostics.DebuggerDisplay("Events: {_events}")]
public sealed class CitrixObservableLifecycleEventSource : ICitrixLifecycleEventSource
{
    /// <summary>The lifecycle event stream.</summary>
    private readonly IObservable<CitrixLifecycleEvent> _events;

    /// <summary>Initializes a new instance of the <see cref="CitrixObservableLifecycleEventSource" /> class.</summary>
    /// <param name="events">The lifecycle event stream.</param>
    public CitrixObservableLifecycleEventSource(IObservable<CitrixLifecycleEvent> events)
    {
        Throw.IfNull(events);
        _events = events;
    }

    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IObservable<CitrixLifecycleEvent> ObserveLifecycleEvents() => _events;
}
