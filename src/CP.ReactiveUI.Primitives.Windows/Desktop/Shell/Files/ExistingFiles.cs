// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files;
#endif

/// <summary>Selects whether files that are already in the folder are reported.</summary>
public enum ExistingFiles
{
    /// <summary>Report the files that are there when the subscription starts, and then the new ones.</summary>
    Include = 0,

    /// <summary>Report only files that are created or written after the subscription started.</summary>
    Ignore = 1,
}
