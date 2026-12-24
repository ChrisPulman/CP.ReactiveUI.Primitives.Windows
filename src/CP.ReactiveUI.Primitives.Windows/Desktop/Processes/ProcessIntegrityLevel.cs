// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Processes;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Processes;
#endif

/// <summary>Defines the integrity levels of processes. A process cannot send input, and cannot send most messages, to a process with a higher level.</summary>
public enum ProcessIntegrityLevel
{
    /// <summary>The process has nearly no access.</summary>
    Untrusted = 0,

    /// <summary>The process is in a sandbox, for example a page of a web browser.</summary>
    Low = 0x1000,

    /// <summary>The process has the rights of a standard user.</summary>
    Medium = 0x2000,

    /// <summary>The process has slightly more rights than a standard user.</summary>
    MediumPlus = 0x2100,

    /// <summary>The process is elevated.</summary>
    High = 0x3000,

    /// <summary>The process belongs to Windows or is a service.</summary>
    System = 0x4000,

    /// <summary>The process is protected by Windows.</summary>
    Protected = 0x5000,
}
