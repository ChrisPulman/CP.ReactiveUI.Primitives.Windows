// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Answers the questions of the virtual desktop members from test data.</summary>
/// <param name="result">The HRESULT of each method.</param>
/// <param name="currentDesktopId">The virtual desktop of every window.</param>
#if NET
[System.Runtime.InteropServices.Marshalling.GeneratedComClass]
internal sealed partial class FakeVirtualDesktopManager(int result, Guid currentDesktopId) : IVirtualDesktopManager
#else
internal sealed class FakeVirtualDesktopManager(int result, Guid currentDesktopId) : IVirtualDesktopManager
#endif
{
    /// <summary>Gets the windows of the questions.</summary>
    internal List<IntPtr> Windows { get; } = [];

    /// <summary>Gets the virtual desktop to which the last window was moved.</summary>
    internal Guid Target { get; private set; }

    /// <inheritdoc />
    public int IsWindowOnCurrentVirtualDesktop(IntPtr topLevelWindow, out bool onCurrentDesktop)
    {
        Windows.Add(topLevelWindow);
        onCurrentDesktop = true;
        return result;
    }

    /// <inheritdoc />
    public int GetWindowDesktopId(IntPtr topLevelWindow, out Guid desktopId)
    {
        Windows.Add(topLevelWindow);
        desktopId = currentDesktopId;
        return result;
    }

    /// <inheritdoc />
    public int MoveWindowToDesktop(IntPtr topLevelWindow, ref Guid desktopId)
    {
        Windows.Add(topLevelWindow);
        Target = desktopId;
        return result;
    }
}
