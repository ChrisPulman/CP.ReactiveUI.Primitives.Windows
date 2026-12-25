// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.UI.Shell.PropertiesSystem;

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Taskbar;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Taskbar;
#endif

/// <summary>Calls the functions of Windows for Application User Model IDs.</summary>
internal sealed unsafe class WindowsAppIdentityApi : IAppIdentityApi
{
    /// <inheritdoc />
    public string? GetProcessId()
    {
        // Windows returns an error and no text when the process did not set an ID.
        _ = PInvoke.GetCurrentProcessExplicitAppUserModelID(out var applicationId);
        var text = Marshal.PtrToStringUni((IntPtr)applicationId.Value);
        PInvoke.CoTaskMemFree(applicationId.Value);
        return text;
    }

    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public HRESULT SetProcessId(string applicationId) => PInvoke.SetCurrentProcessExplicitAppUserModelID(applicationId);

    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsWindow(IntPtr windowHandle) => User32Api.IsWindow(windowHandle);

    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public HRESULT GetWindowStore(IntPtr windowHandle, out IPropertyStore* store) => PInvoke.SHGetPropertyStoreForWindow((HWND)windowHandle, out store);
}
