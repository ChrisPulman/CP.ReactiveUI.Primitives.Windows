// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace CP.ReactiveUI.Primitives.Windows.Integrations.Citrix.Ipc;

/// <summary>Identifies a Citrix virtual-channel event kind.</summary>
public enum CitrixVirtualChannelEventKind
{
    /// <summary>A channel was opened.</summary>
    Opened = 0,

    /// <summary>A channel was closed.</summary>
    Closed = 1,

    /// <summary>A write operation completed or changed state.</summary>
    WriteCompleted = 2,

    /// <summary>A feature was registered.</summary>
    FeatureRegistered = 3,

    /// <summary>Incoming data was received.</summary>
    DataReceived = 4,

    /// <summary>The adapter reported a state transition.</summary>
    StateChanged = 5,

    /// <summary>The adapter reported an error.</summary>
    AdapterError = 6,
}
