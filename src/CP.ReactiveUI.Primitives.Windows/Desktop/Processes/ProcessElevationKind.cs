// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Processes;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Processes;
#endif

/// <summary>Defines how User Account Control treats a process.</summary>
public enum ProcessElevationKind
{
    /// <summary>Windows did not report a kind.</summary>
    None = 0,

    /// <summary>The user has only one set of rights: a standard user, a service, or an administrator without User Account Control.</summary>
    Default = 1,

    /// <summary>The user is an administrator, and the process has the rights of one.</summary>
    Full = 2,

    /// <summary>The user is an administrator, and the process runs without the rights of one. The user can confirm a start with these rights.</summary>
    Limited = 3,
}
