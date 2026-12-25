// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring;
#endif

/// <summary>Compares two sessions without the time of the last input, which changes with almost every read.</summary>
internal sealed class WindowsSessionComparer : IEqualityComparer<WindowsSession>
{
    /// <summary>Gets the shared comparer.</summary>
    internal static WindowsSessionComparer Instance { get; } = new();

    /// <inheritdoc />
    public bool Equals(WindowsSession? x, WindowsSession? y) => (x! with { LastInputTime = y!.LastInputTime }) == y;

    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int GetHashCode(WindowsSession obj) => obj.SessionId;
}
