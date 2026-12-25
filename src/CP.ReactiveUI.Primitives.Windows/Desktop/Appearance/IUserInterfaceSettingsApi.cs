// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Appearance;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Appearance;
#endif

/// <summary>Calls the Windows Runtime class Windows.UI.ViewManagement.UISettings through its binary interface.</summary>
internal interface IUserInterfaceSettingsApi
{
    /// <summary>Initializes the Windows Runtime on the current thread for the multithreaded apartment.</summary>
    /// <returns>The HRESULT, which is a failure on a thread that belongs to another apartment already.</returns>
    int Initialize();

    /// <summary>Balances a successful call of <see cref="Initialize" />.</summary>
    void Uninitialize();

    /// <summary>Creates a Windows Runtime object.</summary>
    /// <param name="className">The runtime class name.</param>
    /// <param name="interfaceId">The interface to return.</param>
    /// <param name="instance">The interface pointer, which the caller releases.</param>
    /// <returns>The HRESULT.</returns>
    int Activate(string className, Guid interfaceId, out IntPtr instance);

    /// <summary>Releases an interface pointer.</summary>
    /// <param name="instance">The interface pointer.</param>
    void Release(IntPtr instance);

    /// <summary>Calls IUISettings3.GetColorValue.</summary>
    /// <param name="settings">The IUISettings3 pointer.</param>
    /// <param name="colorType">The color to read.</param>
    /// <param name="color">The color.</param>
    /// <returns>The HRESULT.</returns>
    int GetColorValue(IntPtr settings, UserInterfaceColorType colorType, out UserInterfaceColor color);

    /// <summary>Calls the getter of IUISettings2.TextScaleFactor.</summary>
    /// <param name="settings">The IUISettings2 pointer.</param>
    /// <param name="factor">The factor, from 1 to 2.25.</param>
    /// <returns>The HRESULT.</returns>
    int GetTextScaleFactor(IntPtr settings, out double factor);
}
