// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Lifecycle;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Lifecycle;
#endif

/// <summary>Defines which starts of an application share one instance.</summary>
public enum SingleInstanceScope
{
    /// <summary>One instance for the current user in the current Windows session.</summary>
    Session = 0,

    /// <summary>One instance for the current user in all sessions of the computer, for example console and Remote Desktop.</summary>
    User = 1,
}
