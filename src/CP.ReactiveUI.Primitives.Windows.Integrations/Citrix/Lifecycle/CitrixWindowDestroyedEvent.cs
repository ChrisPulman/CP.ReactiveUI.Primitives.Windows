// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace CP.ReactiveUI.Primitives.Windows.Integrations.Citrix.Lifecycle;

/// <summary>Represents a Citrix client window destruction event.</summary>
[System.Diagnostics.DebuggerDisplay("Destroyed window {Window.WindowHandle} at {Timestamp}")]
public sealed class CitrixWindowDestroyedEvent : CitrixLifecycleEvent
{
    /// <summary>Initializes a new instance of the <see cref="CitrixWindowDestroyedEvent" /> class.</summary>
    /// <param name="window">The Citrix window payload.</param>
    /// <param name="timestamp">The event timestamp.</param>
    public CitrixWindowDestroyedEvent(CitrixWindowInfo window, DateTimeOffset timestamp)
        : base(timestamp, EventMask.None)
    {
        Window = window ?? CitrixWindowInfo.Empty;
    }

    /// <summary>Gets the Citrix window payload.</summary>
    public CitrixWindowInfo Window { get; }
}
