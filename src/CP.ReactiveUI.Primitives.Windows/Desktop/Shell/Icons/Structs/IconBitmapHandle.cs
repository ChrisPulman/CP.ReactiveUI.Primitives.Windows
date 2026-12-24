// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Icons.Structs;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Icons.Structs;
#endif
/// <summary>Stores one HBITMAP field of the native icon information structures.</summary>
[StructLayout(LayoutKind.Sequential)]
internal readonly record struct IconBitmapHandle
{
    /// <summary>The native bitmap handle.</summary>
    private readonly IntPtr _value;

    /// <summary>Creates a handle that does not own the bitmap.</summary>
    /// <returns>A handle whose disposal does not delete the bitmap.</returns>
    internal SafeHBitmapHandle CreateView() => new(_value, ownsHandle: false);

    /// <summary>Creates a handle that owns the bitmap.</summary>
    /// <returns>A handle whose disposal deletes the bitmap.</returns>
    internal SafeHBitmapHandle CreateOwner() => new(_value);

    /// <summary>Stores the native value of a bitmap handle without taking ownership.</summary>
    /// <param name="bitmapHandle">The bitmap handle, or <see langword="null" /> to clear the field.</param>
    internal void Set(SafeHBitmapHandle bitmapHandle) =>
        Unsafe.AsRef(in _value) = bitmapHandle is null
            ? IntPtr.Zero
            : bitmapHandle.UseNativeHandle(static nativeHandle => nativeHandle);

    /// <summary>Deletes the bitmap, when there is one, and clears the field.</summary>
    internal void Delete()
    {
        CreateOwner().Dispose();
        Unsafe.AsRef(in _value) = IntPtr.Zero;
    }
}
