// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring;
#endif

/// <summary>Compares two session lists item by item, without the times of the last input.</summary>
internal sealed class WindowsSessionListComparer : IEqualityComparer<IReadOnlyList<WindowsSession>>
{
    /// <summary>Gets the shared comparer.</summary>
    internal static WindowsSessionListComparer Instance { get; } = new();

    /// <inheritdoc />
    public bool Equals(IReadOnlyList<WindowsSession>? x, IReadOnlyList<WindowsSession>? y)
    {
        if (x!.Count != y!.Count)
        {
            return false;
        }

        for (var index = 0; index < x.Count; index++)
        {
            if (!WindowsSessionComparer.Instance.Equals(x[index], y[index]))
            {
                return false;
            }
        }

        return true;
    }

    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int GetHashCode(IReadOnlyList<WindowsSession> obj) => obj.Count;
}
