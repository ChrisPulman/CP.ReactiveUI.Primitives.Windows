// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Power;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Power;
#endif

/// <summary>Whether the user is at the computer, as Windows sees it for power management.</summary>
public enum UserPresence
{
    /// <summary>The user is at the computer.</summary>
    Present = 0,

    /// <summary>The user is not at the computer.</summary>
    NotPresent = 1,

    /// <summary>The user gave no input for some time. This time depends on the power plan, so it is not an idle timer.</summary>
    Inactive = 2,
}
