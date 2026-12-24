// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using Windows.Win32.System.Wmi;

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Presents scripted statuses and CIM objects as a native enumerator.</summary>
internal sealed unsafe class WbemRowsStub : IDisposable
{
    /// <summary>The slots in the enumerator method table.</summary>
    private const int SlotCount = 8;

    /// <summary>The slot that reads rows.</summary>
    private const int NextSlot = 4;

    /// <summary>The scripted reads.</summary>
    private readonly Queue<(int Status, IntPtr Row)> _reads;

    /// <summary>The native object.</summary>
    private readonly ComObjectStub _native;

    /// <summary>Initializes a new instance of the <see cref="WbemRowsStub"/> class.</summary>
    /// <param name="reads">The status and row of each read. A zero pointer means no row.</param>
    internal WbemRowsStub(params (int Status, IntPtr Row)[] reads)
    {
        _reads = new(reads);
        NextCall next = Next;
        _native = new(typeof(IEnumWbemClassObject).GUID, SlotCount, (NextSlot, next));
    }

    /// <summary>Reads rows.</summary>
    /// <param name="self">The enumerator.</param>
    /// <param name="timeout">The wait in milliseconds.</param>
    /// <param name="count">The requested number of rows.</param>
    /// <param name="rows">Receives the rows.</param>
    /// <param name="returned">Receives the number of rows.</param>
    /// <returns>The native status.</returns>
    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    private delegate int NextCall(IntPtr self, int timeout, uint count, IntPtr* rows, uint* returned);

    /// <summary>Gets the wait of each read in milliseconds.</summary>
    internal List<int> Timeouts { get; } = [];

    /// <summary>Gets the native object.</summary>
    internal IntPtr Pointer => _native.Pointer;

    /// <summary>Gets the number of references.</summary>
    internal int References => _native.References;

    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Dispose() => _native.Dispose();

    /// <summary>Returns the next scripted read.</summary>
    /// <param name="self">The enumerator.</param>
    /// <param name="timeout">The wait in milliseconds.</param>
    /// <param name="count">The requested number of rows.</param>
    /// <param name="rows">Receives the rows.</param>
    /// <param name="returned">Receives the number of rows.</param>
    /// <returns>The native status.</returns>
    private int Next(IntPtr self, int timeout, uint count, IntPtr* rows, uint* returned)
    {
        Timeouts.Add(timeout);
        var (status, row) = _reads.Dequeue();
        *rows = row;
        *returned = row == IntPtr.Zero ? 0U : count;
        return status;
    }
}
