// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using Windows.Win32.Foundation;
using Windows.Win32.UI.Shell.PropertiesSystem;

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Taskbar;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Taskbar;
#endif

/// <summary>Defines the functions of Windows for Application User Model IDs, so that tests can replace them.</summary>
internal unsafe interface IAppIdentityApi
{
    /// <summary>Gets the ID of this process.</summary>
    /// <returns>The ID, or null when the process did not set one.</returns>
    string? GetProcessId();

    /// <summary>Sets the ID of this process.</summary>
    /// <param name="applicationId">The ID.</param>
    /// <returns>The native status.</returns>
    HRESULT SetProcessId(string applicationId);

    /// <summary>Determines whether a window exists.</summary>
    /// <param name="windowHandle">The window.</param>
    /// <returns><see langword="true" /> when it exists.</returns>
    bool IsWindow(IntPtr windowHandle);

    /// <summary>Gets the values that a window has for the taskbar.</summary>
    /// <param name="windowHandle">The window.</param>
    /// <param name="store">Receives the property store, which the caller releases.</param>
    /// <returns>The native status.</returns>
    HRESULT GetWindowStore(IntPtr windowHandle, out IPropertyStore* store);
}
