// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files;
#endif

/// <summary>
/// Reads the native structure <c>SHQUERYRBINFO</c>, which holds a 4-byte size and then two 8-byte numbers. 32-bit Windows packs it, and
/// 64-bit Windows aligns the numbers to 8 bytes. So the first number starts at the size of a pointer on both.
/// </summary>
internal static class RecycleBinRecord
{
    /// <summary>Creates an empty structure that contains its own size.</summary>
    /// <param name="pointerSize">The size of a pointer in the process.</param>
    /// <returns>The structure.</returns>
    internal static byte[] Create(int pointerSize)
    {
        var record = new byte[pointerSize + sizeof(long) + sizeof(long)];
        record[0] = checked((byte)record.Length);
        return record;
    }

    /// <summary>Reads the numbers of a structure.</summary>
    /// <param name="record">The structure that Windows filled.</param>
    /// <param name="pointerSize">The size of a pointer in the process.</param>
    /// <returns>The content of the Recycle Bin.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static RecycleBinInfo Read(byte[] record, int pointerSize) => new()
    {
        TotalBytes = BitConverter.ToInt64(record, pointerSize),
        ItemCount = BitConverter.ToInt64(record, pointerSize + sizeof(long)),
    };
}
