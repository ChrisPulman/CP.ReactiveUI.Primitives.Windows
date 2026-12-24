// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace CP.ReactiveUI.Primitives.Windows.Native.Kernel;

/// <summary>Reads text that native functions copy into caller-allocated buffers.</summary>
internal static class NativeTextBuffer
{
    /// <summary>The Win32 error returned when a buffer is too small.</summary>
    internal const int ErrorInsufficientBuffer = 122;

    /// <summary>The character capacity of the first buffer.</summary>
    private const int InitialCapacity = 512;

    /// <summary>The factor by which the capacity grows after a truncated read.</summary>
    private const int GrowthFactor = 8;

    /// <summary>The largest capacity, which holds the longest Windows path and its terminating null.</summary>
    private const int MaximumCapacity = InitialCapacity * GrowthFactor * GrowthFactor;

    /// <summary>Reads text up to the first null character, or the whole buffer when there is none.</summary>
    /// <param name="buffer">The filled buffer.</param>
    /// <returns>The text without its terminating null.</returns>
    internal static string ReadNullTerminated(ReadOnlySpan<char> buffer)
    {
        var length = buffer.IndexOf('\0');
        return (length < 0 ? buffer : buffer.Slice(0, length)).ToString();
    }

    /// <summary>Reads text of unknown length and repeats the read with a larger buffer while the text is truncated.</summary>
    /// <param name="reader">The native read operation.</param>
    /// <param name="getLastError">Gets the Win32 error of a failed read.</param>
    /// <returns>The text, or null when the native function fails.</returns>
    internal static unsafe string ReadGrowing(NativeTextReader reader, Func<int> getLastError)
    {
        char* initialBuffer = stackalloc char[InitialCapacity];
        var count = reader(initialBuffer, InitialCapacity);
        if (!IsTruncated(count, InitialCapacity, getLastError))
        {
            return CreateText(initialBuffer, count);
        }

        var capacity = InitialCapacity;
        do
        {
            capacity *= GrowthFactor;
            Span<char> largerBuffer = new char[capacity];
            fixed (char* largerBufferPointer = largerBuffer)
            {
                count = reader(largerBufferPointer, capacity);
                if (!IsTruncated(count, capacity, getLastError))
                {
                    return CreateText(largerBufferPointer, count);
                }
            }
        }
        while (capacity < MaximumCapacity);

        return null;
    }

    /// <summary>Determines whether a read needs a larger buffer.</summary>
    /// <param name="count">The number of copied characters.</param>
    /// <param name="capacity">The buffer capacity.</param>
    /// <param name="getLastError">Gets the Win32 error of a failed read.</param>
    /// <returns><see langword="true"/> when the text filled the buffer or did not fit.</returns>
    private static bool IsTruncated(int count, int capacity, Func<int> getLastError) =>
        count > 0 ? count >= capacity - 1 : getLastError() == ErrorInsufficientBuffer;

    /// <summary>Creates text from a completed read.</summary>
    /// <param name="buffer">The filled buffer.</param>
    /// <param name="count">The number of copied characters.</param>
    /// <returns>The text, or null when nothing was copied.</returns>
    private static unsafe string CreateText(char* buffer, int count) => count <= 0 ? null : new(buffer, 0, count);
}
