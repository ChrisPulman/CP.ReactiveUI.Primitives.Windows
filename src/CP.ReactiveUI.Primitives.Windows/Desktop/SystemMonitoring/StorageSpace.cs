// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring;
#endif

/// <summary>Reports the space of the volume that contains a folder.</summary>
[DebuggerDisplay("{Directory,nq}: {AvailableBytes} of {TotalBytes} bytes")]
public sealed record StorageSpace
{
    /// <summary>Gets the full path of the folder that was read.</summary>
    public string Directory { get; internal init; } = string.Empty;

    /// <summary>Gets the free bytes that the current user can use. A quota can make this smaller than <see cref="FreeBytes"/>.</summary>
    public long AvailableBytes { get; internal init; }

    /// <summary>Gets the free bytes of the volume.</summary>
    public long FreeBytes { get; internal init; }

    /// <summary>Gets the size of the volume in bytes. With a quota this is the part that the current user can use.</summary>
    public long TotalBytes { get; internal init; }

    /// <summary>Gets the available share of the volume, from 0 to 1.</summary>
    public double AvailableFraction => (double)AvailableBytes / Math.Max(1, TotalBytes);
}
