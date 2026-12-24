// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Taskbar;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Taskbar;
#endif

/// <summary>Defines the documents that Windows collects for a jump list. The values are those of KNOWNDESTCATEGORY.</summary>
public enum JumpListDocuments
{
    /// <summary>No documents.</summary>
    None = 0,

    /// <summary>The documents that the user opens often.</summary>
    Frequent = 1,

    /// <summary>The documents that the user opened last.</summary>
    Recent = 2,
}
