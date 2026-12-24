// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Printing;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Printing;
#endif

/// <summary>Compares two states of the same print queue.</summary>
internal sealed class PrintQueueComparer : IEqualityComparer<PrintQueueSnapshot>
{
    /// <summary>Gets the shared comparer.</summary>
    internal static PrintQueueComparer Instance { get; } = new();

    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool Equals(PrintQueueSnapshot? x, PrintQueueSnapshot? y) =>
        x!.Conditions == y!.Conditions && x.WorksOffline == y.WorksOffline && PrinterListComparer.AreEqual(x.Jobs, y.Jobs);

    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int GetHashCode(PrintQueueSnapshot obj) => obj.Jobs.Count;
}
