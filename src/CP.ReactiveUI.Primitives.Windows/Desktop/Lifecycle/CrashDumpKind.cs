// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Lifecycle;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Lifecycle;
#endif

/// <summary>Defines how much memory of a process a crash dump contains.</summary>
public enum CrashDumpKind
{
    /// <summary>The threads with their stacks, the modules and the handles. The file is small.</summary>
    Mini = 0,

    /// <summary>The writable memory as well, which includes the managed objects. This is enough for most problems.</summary>
    Heap = 1,

    /// <summary>All memory. The file is as large as the memory of the process.</summary>
    Full = 2,
}
