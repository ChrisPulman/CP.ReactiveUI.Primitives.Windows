// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Security;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Security;
#endif

/// <summary>The health of a security category.</summary>
public enum SecurityHealth
{
    /// <summary>The category needs no attention.</summary>
    Good = 0,

    /// <summary>Windows does not watch the category.</summary>
    NotMonitored = 1,

    /// <summary>The computer may be at risk.</summary>
    Poor = 2,

    /// <summary>The protection is paused.</summary>
    Snoozed = 3,
}
