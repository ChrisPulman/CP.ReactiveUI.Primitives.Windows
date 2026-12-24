// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace CP.ReactiveUI.Primitives.Windows.Native.Gdi.SafeHandles;

/// <summary>Provides a safe handle that restores a GDI object's previous selection.</summary>
[System.Diagnostics.DebuggerDisplay("SafeSelectObjectHandle: {_deviceContext}")]
public class SafeSelectObjectHandle : SafeHandleZeroOrMinusOneIsInvalid
{
    /// <summary>Defines the handle value that reports a failed region selection.</summary>
    private static readonly IntPtr _selectionError = new(-1);

    /// <summary>Stores the referenced device context whose selected object is restored on release.</summary>
    private readonly SafeHandle _deviceContext;

    /// <summary>Initializes a new instance of the <see cref="T:CP.ReactiveUI.Primitives.Windows.Native.Gdi.SafeHandles.SafeSelectObjectHandle" /> class.</summary>
    public SafeSelectObjectHandle()
        : base(ownsHandle: true) { }

    /// <summary>Initializes a new instance of the <see cref="T:CP.ReactiveUI.Primitives.Windows.Native.Gdi.SafeHandles.SafeSelectObjectHandle" /> class and selects an object.</summary>
    /// <param name="deviceContextHandle">The device context in which to select the object.</param>
    /// <param name="newObjectSafeHandle">The GDI object to select.</param>
    public SafeSelectObjectHandle(SafeHandle deviceContextHandle, SafeHandle newObjectSafeHandle)
        : base(ownsHandle: true)
    {
        var referenceAdded = false;
        var selected = false;
        try
        {
            deviceContextHandle?.DangerousAddRef(ref referenceAdded);
            var previousObject = GdiSafeHandleApi.Current.SelectObject(deviceContextHandle, newObjectSafeHandle);
            selected = previousObject != IntPtr.Zero && previousObject != _selectionError;
            SetHandle(previousObject);
            _deviceContext = deviceContextHandle;
        }
        finally
        {
            // ReleaseHandle does not run for an invalid handle, so the reference is returned here.
            if (referenceAdded && !selected)
            {
                deviceContextHandle.DangerousRelease();
            }
        }
    }

    /// <inheritdoc />
    protected override bool ReleaseHandle()
    {
        if (_deviceContext is null)
        {
            return false;
        }

        try
        {
            _ = GdiSafeHandleApi.Current.RestoreObject(_deviceContext, handle);
            return true;
        }
        finally
        {
            _deviceContext.DangerousRelease();
        }
    }
}
