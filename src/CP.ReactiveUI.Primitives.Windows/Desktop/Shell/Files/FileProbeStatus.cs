// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files;
#endif

/// <summary>Names the state of a file.</summary>
internal enum FileProbeStatus
{
    /// <summary>There is no file with this path. It can be a folder.</summary>
    Missing = 0,

    /// <summary>A program writes the file, or this process may not read it.</summary>
    Busy = 1,

    /// <summary>No program writes the file.</summary>
    Ready = 2,
}
