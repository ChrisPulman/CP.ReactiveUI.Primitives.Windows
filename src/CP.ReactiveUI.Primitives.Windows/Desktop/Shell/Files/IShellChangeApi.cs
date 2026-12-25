// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using Windows.Win32.Foundation;
using Windows.Win32.UI.Shell;

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files;
#endif

/// <summary>The functions of Windows for changes in the shell.</summary>
internal interface IShellChangeApi
{
    /// <summary>Gets the function that releases the data of a message. Pass only a lock that <see cref="Lock"/> returned.</summary>
    Func<HANDLE, BOOL> Unlock { get; }

    /// <summary>Asks for a window message after each change.</summary>
    /// <param name="windowHandle">The window that gets the messages.</param>
    /// <param name="message">The message number.</param>
    /// <param name="identifierList">The identifier list of the folder.</param>
    /// <param name="filter">The other options.</param>
    /// <returns>The registration, or zero when Windows refused it.</returns>
    uint Register(IntPtr windowHandle, uint message, IntPtr identifierList, ShellChangeFilter filter);

    /// <summary>Ends the messages.</summary>
    /// <param name="registration">The registration.</param>
    /// <returns>The result of Windows, which is also <see langword="true"/> for an unknown registration.</returns>
    bool Unregister(uint registration);

    /// <summary>Opens the data of a message.</summary>
    /// <param name="change">The first parameter of the message.</param>
    /// <param name="processId">The second parameter of the message.</param>
    /// <param name="items">Receives a pointer to two identifier lists, of which each can be zero.</param>
    /// <param name="kinds">Receives what changed.</param>
    /// <returns>The lock, or zero when there is no data.</returns>
    IntPtr Lock(IntPtr change, uint processId, out IntPtr items, out int kinds);

    /// <summary>Gets the name of an item.</summary>
    /// <param name="identifierList">The identifier list.</param>
    /// <param name="name">Receives the name, which the caller releases as COM task memory.</param>
    /// <returns>The native result.</returns>
    HRESULT GetName(IntPtr identifierList, out IntPtr name);

    /// <summary>Tells the shell about a change.</summary>
    /// <param name="change">What changed.</param>
    /// <param name="itemType">The type of the items.</param>
    /// <param name="firstItem">The first item, or null.</param>
    /// <param name="secondItem">The second item, or null.</param>
    void Notify(SHCNE_ID change, SHCNF_FLAGS itemType, string? firstItem, string? secondItem);
}
