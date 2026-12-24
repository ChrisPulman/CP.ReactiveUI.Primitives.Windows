// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Replaces the native clipboard functions with heap memory, so clipboard data can be exchanged on every platform.</summary>
internal sealed class HeapClipboard : IDisposable
{
    /// <summary>The size of the DROPFILES header in bytes.</summary>
    private const int DropFilesHeaderSize = 20;

    /// <summary>The first identifier given to a registered format.</summary>
    private const int FirstRegisteredFormatId = 0xD000;

    /// <summary>The number of formats registered by all instances, because the library caches the identifiers.</summary>
    private static int _registeredFormats;

    /// <summary>The size of every live allocation.</summary>
    private readonly Dictionary<IntPtr, int> _sizes = new();

    /// <summary>The memory placed on the clipboard for every format.</summary>
    private readonly SortedDictionary<uint, IntPtr> _formats = new();

    /// <summary>The installed overrides.</summary>
    private readonly List<IDisposable> _scopes = new();

    /// <summary>Initializes a new instance of the <see cref="HeapClipboard" /> class.</summary>
    internal HeapClipboard()
    {
        _scopes.Add(ClipboardInfoExtensions.OverrideOperationsForTesting(GetData, _formats.ContainsKey, Allocate, static handle => handle, Free));
        _scopes.Add(ClipboardNativeInfo.OverrideGlobalUnlockForTesting(Unlock));
        _scopes.Add(ClipboardNativeInfo.OverrideGlobalSizeForTesting(handle => _sizes[handle]));
        _scopes.Add(NativeMethods.OverrideSetClipboardDataForTesting(SetData));
        _scopes.Add(NativeMethods.OverrideEmptyClipboardForTesting(Clear));
        unsafe
        {
            _scopes.Add(NativeMethods.OverrideDragQueryFileForTesting(QueryDroppedFile));
        }

        _scopes.Add(ClipboardFormatExtensions.OverrideOperationsForTesting(NextFormat, RegisterFormat, static _ => null, static () => 0));
    }

    /// <summary>Gets or sets the error code of rejected data, or zero to accept the data.</summary>
    internal int RejectionError { get; set; }

    /// <summary>Gets or sets the number of zero bytes added to every allocation, as Windows does when it rounds a size up.</summary>
    internal int Padding { get; set; }

    /// <summary>Gets the number of times that data was offered to the clipboard.</summary>
    internal int SetCount { get; private set; }

    /// <summary>Gets the number of times that the library freed memory.</summary>
    internal int FreeCount { get; private set; }

    /// <summary>Gets the number of times that the library unlocked memory.</summary>
    internal int UnlockCount { get; private set; }

    /// <summary>Gets the number of allocations that are not freed.</summary>
    internal int LiveAllocations => _sizes.Count;

    /// <inheritdoc />
    public void Dispose()
    {
        for (var index = _scopes.Count - 1; index >= 0; index--)
        {
            _scopes[index].Dispose();
        }

        foreach (var handle in _sizes.Keys)
        {
            Marshal.FreeHGlobal(handle);
        }

        _sizes.Clear();
    }

    /// <summary>Places data on the clipboard as another application would.</summary>
    /// <param name="formatId">The clipboard format identifier.</param>
    /// <param name="bytes">The data.</param>
    internal void Put(uint formatId, byte[] bytes)
    {
        var handle = Allocate(GlobalMemorySettings.Movable, new((uint)bytes.Length));
        Marshal.Copy(bytes, 0, handle, bytes.Length);
        _formats[formatId] = handle;
    }

    /// <summary>Determines whether a format is on the clipboard.</summary>
    /// <param name="format">The clipboard format name.</param>
    /// <returns><see langword="true" /> when the format is present.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal bool Contains(string format) => _formats.ContainsKey(ClipboardFormatExtensions.MapFormatToId(format));

    /// <summary>Gives a format a new identifier.</summary>
    /// <param name="format">The clipboard format name.</param>
    /// <returns>The identifier.</returns>
    private static uint RegisterFormat(string format) =>
        string.IsNullOrEmpty(format) ? 0U : (uint)(FirstRegisteredFormatId + Interlocked.Increment(ref _registeredFormats));

    /// <summary>Allocates zeroed memory.</summary>
    /// <param name="settings">The allocation settings.</param>
    /// <param name="size">The requested size.</param>
    /// <returns>The memory handle.</returns>
    private IntPtr Allocate(GlobalMemorySettings settings, UIntPtr size)
    {
        var allocated = (int)size.ToUInt32() + Padding;
        var handle = Marshal.AllocHGlobal(allocated);
        Marshal.Copy(new byte[allocated], 0, handle, allocated);
        _sizes.Add(handle, allocated);
        return handle;
    }

    /// <summary>Counts and frees an allocation.</summary>
    /// <param name="handle">The memory handle.</param>
    /// <returns>Zero.</returns>
    private IntPtr Free(IntPtr handle)
    {
        FreeCount++;
        if (_sizes.Remove(handle))
        {
            Marshal.FreeHGlobal(handle);
        }

        return IntPtr.Zero;
    }

    /// <summary>Counts an unlock.</summary>
    /// <param name="handle">The memory handle.</param>
    /// <returns><see langword="true" />.</returns>
    private bool Unlock(IntPtr handle)
    {
        UnlockCount++;
        return true;
    }

    /// <summary>Gets the memory of a format.</summary>
    /// <param name="formatId">The clipboard format identifier.</param>
    /// <returns>The memory handle, or zero.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private IntPtr GetData(uint formatId) => _formats.TryGetValue(formatId, out var handle) ? handle : IntPtr.Zero;

    /// <summary>Accepts or rejects data.</summary>
    /// <param name="formatId">The clipboard format identifier.</param>
    /// <param name="handle">The memory handle, or zero for a format that is rendered on demand.</param>
    /// <returns>The accepted handle and the error code.</returns>
    private (IntPtr Handle, int Error) SetData(uint formatId, IntPtr handle)
    {
        SetCount++;
        if (RejectionError != 0)
        {
            return (IntPtr.Zero, RejectionError);
        }

        _formats[formatId] = handle;
        return (handle, 0);
    }

    /// <summary>Removes all formats.</summary>
    /// <returns><see langword="true" />, or <see langword="false" /> when the clipboard rejects changes.</returns>
    private bool Clear()
    {
        if (RejectionError != 0)
        {
            return false;
        }

        _formats.Clear();
        return true;
    }

    /// <summary>Gets the format that follows another one.</summary>
    /// <param name="formatId">The previous format identifier, or zero.</param>
    /// <returns>The next format identifier, or zero.</returns>
    private uint NextFormat(uint formatId)
    {
        foreach (var candidate in _formats.Keys)
        {
            if (candidate > formatId)
            {
                return candidate;
            }
        }

        return 0U;
    }

    /// <summary>Answers a dropped-file query as DragQueryFile does.</summary>
    /// <param name="handle">The memory that holds the DROPFILES structure.</param>
    /// <param name="fileIndex">The file index, or uint.MaxValue for the number of files.</param>
    /// <param name="fileName">The buffer for the file name, or null to query its length.</param>
    /// <param name="capacity">The buffer size in characters.</param>
    /// <returns>The number of files, the length of the file name, or the number of copied characters.</returns>
    private unsafe int QueryDroppedFile(IntPtr handle, uint fileIndex, char* fileName, int capacity)
    {
        var bytes = new byte[_sizes[handle]];
        Marshal.Copy(handle, bytes, 0, bytes.Length);
        var files = Encoding.Unicode.GetString(bytes, DropFilesHeaderSize, bytes.Length - DropFilesHeaderSize)
            .Split(['\0'], StringSplitOptions.RemoveEmptyEntries);
        if (fileIndex == uint.MaxValue)
        {
            return files.Length;
        }

        var file = files[(int)fileIndex];
        if (fileName is null)
        {
            return file.Length;
        }

        var count = Math.Min(file.Length, capacity - 1);
        for (var index = 0; index < count; index++)
        {
            fileName[index] = file[index];
        }

        fileName[count] = '\0';
        return count;
    }
}
