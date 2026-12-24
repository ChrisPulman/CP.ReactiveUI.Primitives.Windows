// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Drawing;

namespace CP.ReactiveUI.Primitives.Windows.Native.Gdi.SafeHandles;

/// <summary>Provides a safe handle for a disposable HBITMAP.</summary>
public class SafeHBitmapHandle : SafeObjectHandle
{
    /// <summary>Initializes a new instance of the <see cref="T:CP.ReactiveUI.Primitives.Windows.Native.Gdi.SafeHandles.SafeHBitmapHandle" /> class.</summary>
    public SafeHBitmapHandle()
        : base(ownsHandle: true) { }

    /// <summary>Initializes a new instance of the <see cref="T:CP.ReactiveUI.Primitives.Windows.Native.Gdi.SafeHandles.SafeHBitmapHandle" /> class from an existing handle.</summary>
    /// <param name="preexistingHandle">The existing HBITMAP handle.</param>
    public SafeHBitmapHandle(IntPtr preexistingHandle)
        : base(ownsHandle: true)
    {
        SetHandle(preexistingHandle);
    }

    /// <summary>Initializes a new instance of the <see cref="T:CP.ReactiveUI.Primitives.Windows.Native.Gdi.SafeHandles.SafeHBitmapHandle" /> class from an existing handle.</summary>
    /// <param name="preexistingHandle">The existing HBITMAP handle.</param>
    /// <param name="ownsHandle"><see langword="true" /> to delete the bitmap when this instance is released; otherwise, <see langword="false" />.</param>
    public SafeHBitmapHandle(IntPtr preexistingHandle, bool ownsHandle)
        : base(ownsHandle)
    {
        SetHandle(preexistingHandle);
    }

    /// <summary>Initializes a new instance of the <see cref="T:CP.ReactiveUI.Primitives.Windows.Native.Gdi.SafeHandles.SafeHBitmapHandle" /> class from a bitmap.</summary>
    /// <param name="bitmap">The bitmap from which to obtain an HBITMAP.</param>
    public SafeHBitmapHandle(Bitmap bitmap)
        : base(ownsHandle: true)
    {
        Throw.IfNull(bitmap);
        SetHandle(bitmap.GetHbitmap());
    }

    /// <summary>Uses the native handle while this safe handle is reference-counted.</summary>
    /// <typeparam name="T">The result type.</typeparam>
    /// <param name="handleAction">The action that uses the native handle.</param>
    /// <returns>The action result.</returns>
    internal T UseNativeHandle<T>(Func<IntPtr, T> handleAction)
    {
        Throw.IfNull(handleAction);
        var handleAcquired = false;
        try
        {
            DangerousAddRef(ref handleAcquired);
            return handleAction(handle);
        }
        finally
        {
            if (handleAcquired)
            {
                DangerousRelease();
            }
        }
    }
}
