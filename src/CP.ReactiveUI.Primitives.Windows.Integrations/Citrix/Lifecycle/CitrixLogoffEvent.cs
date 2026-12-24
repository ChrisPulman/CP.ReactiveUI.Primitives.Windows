// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace CP.ReactiveUI.Primitives.Windows.Integrations.Citrix.Lifecycle;

/// <summary>Represents a Citrix client logoff event.</summary>
public sealed class CitrixLogoffEvent : CitrixSessionLifecycleEvent
{
    /// <summary>Initializes a new instance of the <see cref="CitrixLogoffEvent" /> class.</summary>
    /// <param name="session">The Citrix session payload.</param>
    /// <param name="timestamp">The event timestamp.</param>
    public CitrixLogoffEvent(CitrixSessionInfo session, DateTimeOffset timestamp)
        : base(session, timestamp, EventMask.Logoff)
    {
    }
}
