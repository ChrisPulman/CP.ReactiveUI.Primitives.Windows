// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using System.Windows.Forms;

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Owns a visible window with a title, whose thread does not read messages until the window is disposed.</summary>
internal sealed class UnresponsiveWindow : IDisposable
{
    /// <summary>The style of a visible window with a title bar.</summary>
    internal const int VisibleWindowStyle = 0x10C80000;

    /// <summary>The extended style of a window that does not take the input from the other windows.</summary>
    internal const int NoActivateStyle = 0x08000000;

    /// <summary>Provides the handle after the window is created.</summary>
    private readonly TaskCompletionSource<IntPtr> _handle = new(TaskCreationOptions.RunContinuationsAsynchronously);

    /// <summary>Ends the wait of the window thread.</summary>
    private readonly ManualResetEventSlim _release = new();

    /// <summary>Stores the thread which owns the window.</summary>
    private readonly Thread _thread;

    /// <summary>Initializes a new instance of the <see cref="UnresponsiveWindow"/> class.</summary>
    /// <param name="title">The title of the window.</param>
    internal UnresponsiveWindow(string title)
    {
        _thread = new(() => Run(title)) { IsBackground = true, Name = "Test window without message loop" };

        // A wait on a single-threaded apartment would answer sent messages.
        _thread.SetApartmentState(ApartmentState.MTA);
        _thread.Start();
    }

    /// <summary>Gets the window handle.</summary>
    internal Task<IntPtr> Handle => _handle.Task;

    /// <inheritdoc />
    public void Dispose()
    {
        _release.Set();
        _thread.Join();
        _release.Dispose();
    }

    /// <summary>Creates the window and keeps its thread busy.</summary>
    /// <param name="title">The title of the window.</param>
    private void Run(string title)
    {
        var window = new NativeWindow();
        window.CreateHandle(new() { Caption = title, Style = VisibleWindowStyle, ExStyle = NoActivateStyle, Width = TwoHundred, Height = Hundred });
        _handle.SetResult(window.Handle);
        _release.Wait();
        window.DestroyHandle();
    }
}
