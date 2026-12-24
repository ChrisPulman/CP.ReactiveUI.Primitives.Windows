// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Enums;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Input.Enums;
#endif

/// <summary>Tells whether the user works with the computer.</summary>
public enum UserActivityState
{
    /// <summary>The last input is more recent than the idle time.</summary>
    Active = 0,

    /// <summary>There was no input for the idle time.</summary>
    Idle = 1,
}
