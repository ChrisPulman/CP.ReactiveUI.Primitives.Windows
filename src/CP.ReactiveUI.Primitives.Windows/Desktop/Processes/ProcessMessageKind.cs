// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Processes;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Processes;
#endif

/// <summary>Describes what a <see cref="ProcessMessage"/> contains.</summary>
public enum ProcessMessageKind
{
    /// <summary>No message.</summary>
    None = 0,

    /// <summary>The program started.</summary>
    Started = 1,

    /// <summary>The program wrote a line to its standard output.</summary>
    Output = 2,

    /// <summary>The program wrote a line to its standard error.</summary>
    Error = 3,

    /// <summary>The program ended. This is the last message.</summary>
    Exited = 4,
}
