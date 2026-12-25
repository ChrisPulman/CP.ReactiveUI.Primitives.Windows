// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files;
#endif

/// <summary>Reports the content of the Recycle Bin at one moment.</summary>
[DebuggerDisplay("{ItemCount} items, {TotalBytes} bytes")]
public sealed record RecycleBinInfo
{
    /// <summary>Gets the number of items.</summary>
    public long ItemCount { get; internal init; }

    /// <summary>Gets the size of all items in bytes.</summary>
    public long TotalBytes { get; internal init; }
}
