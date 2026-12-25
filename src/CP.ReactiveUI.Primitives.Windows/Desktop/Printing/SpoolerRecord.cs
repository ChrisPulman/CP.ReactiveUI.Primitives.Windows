// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Printing;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Printing;
#endif

/// <summary>
/// Reads one structure of the print spooler. The structures start with fields of pointer size, mostly texts in the same buffer, which are
/// followed by 32-bit numbers. So the positions are right in 32-bit and in 64-bit processes.
/// </summary>
internal readonly unsafe ref struct SpoolerRecord
{
    /// <summary>The start of the structure.</summary>
    private readonly byte* _address;

    /// <summary>The start of the numbers.</summary>
    private readonly uint* _numbers;

    /// <summary>Initializes a new instance of the <see cref="SpoolerRecord"/> struct.</summary>
    /// <param name="address">The start of the structure.</param>
    /// <param name="slots">The number of fields of pointer size.</param>
    internal SpoolerRecord(byte* address, int slots)
    {
        _address = address;
        _numbers = (uint*)(address + (slots * sizeof(nint)));
    }

    /// <summary>Gets a number that Windows stores in the first field of pointer size.</summary>
    internal int Identifier => *(int*)_address;

    /// <summary>Gets the size of a structure, which ends with a number.</summary>
    /// <param name="slots">The number of fields of pointer size.</param>
    /// <param name="numbers">The number of 32-bit fields.</param>
    /// <returns>The size with the space that aligns the next structure.</returns>
    internal static int GetSize(int slots, int numbers)
    {
        var size = (slots * sizeof(nint)) + (numbers * sizeof(uint));
        return size + (size % sizeof(nint));
    }

    /// <summary>Copies a text.</summary>
    /// <param name="slot">The index of the field of pointer size.</param>
    /// <returns>The text, or null.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal string? GetText(int slot) => Marshal.PtrToStringUni(((nint*)_address)[slot]);

    /// <summary>Gets a number.</summary>
    /// <param name="index">The index of the 32-bit field.</param>
    /// <returns>The number.</returns>
    internal int GetNumber(int index) => unchecked((int)_numbers[index]);

    /// <summary>Converts a time in UTC.</summary>
    /// <param name="index">The index of the 32-bit field where the time starts.</param>
    /// <returns>The time, or null when it is not set.</returns>
    internal DateTimeOffset? GetTime(int index)
    {
        var time = (PrinterSystemTime*)(_numbers + index);
        return time->Year == 0
            ? null
            : new DateTimeOffset(time->Year, time->Month, time->Day, time->Hour, time->Minute, time->Second, time->Milliseconds, TimeSpan.Zero);
    }
}
