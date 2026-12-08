// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace CP.ReactiveUI.Primitives.Windows.Integrations.Citrix.Ipc;

/// <summary>Describes the outcome of a Citrix virtual-channel IPC operation.</summary>
public enum CitrixVirtualChannelStatus
{
    /// <summary>The operation completed successfully.</summary>
    Success = 0,

    /// <summary>The operation was accepted and will complete asynchronously through adapter events.</summary>
    Pending = 1,

    /// <summary>The virtual-driver host does not support the operation.</summary>
    NotSupported = 2,

    /// <summary>The operation failed because an input was invalid.</summary>
    InvalidParameter = 3,

    /// <summary>The operation failed because the channel is closed.</summary>
    Closed = 4,

    /// <summary>The operation failed.</summary>
    Failed = 5,
}
