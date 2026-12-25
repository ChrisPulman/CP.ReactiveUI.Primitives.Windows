// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Media;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Media;
#endif

/// <summary>Defines whether an application currently plays or records sound.</summary>
public enum AudioSessionState
{
    /// <summary>The session has no running stream.</summary>
    Inactive = 0,

    /// <summary>The session plays or records.</summary>
    Active = 1,

    /// <summary>The session has no streams left.</summary>
    Expired = 2,
}
