// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Runs the shared message loop on the test thread with a fake native window.</summary>
internal sealed class FakeMessageWindow : IDisposable
{
    /// <summary>The handle of the fake window.</summary>
    internal const long WindowHandle = 0x2468;

    /// <summary>The result of the fake default window procedure.</summary>
    internal const uint DefaultResult = 77U;

    /// <summary>The class atom of the fake window class.</summary>
    private const ushort ClassAtom = 9;

    /// <summary>The offset of the window procedure in WNDCLASSEXW.</summary>
    private const int WindowProcedureOffset = 8;

    /// <summary>The steps that the message loop runs, one for each message. Another thread can also post a message.</summary>
    private readonly System.Collections.Concurrent.ConcurrentQueue<Action> _steps = new();

    /// <summary>The message loops that were started and did not run yet.</summary>
    private readonly Queue<Action> _loops = new();

    /// <summary>The scopes that restore the native operations.</summary>
    private readonly IDisposable[] _scopes;

    /// <summary>The window procedure of the registered class.</summary>
    private WndProc _windowProcedure;

    /// <summary>Tracks a request to end the message loop.</summary>
    private bool _isQuitRequested;

    /// <summary>Initializes a new instance of the <see cref="FakeMessageWindow"/> class.</summary>
    public FakeMessageWindow() =>
        _scopes =
        [
            SharedMessageWindow.OverrideMessageLoopHostForTesting(_loops.Enqueue, static () => 0, PostMessage),
            SharedMessageWindow.NativeMethods.OverrideStringPinningOperationsForTesting(RegisterClass, UnregisterClass, CreateWindow),
            SharedMessageWindow.OverrideMessageDispatchForTesting(DefaultWindowProcedure, _ => _isQuitRequested = true),
        ];

    /// <summary>Gets or sets a value indicating whether the window class can be registered.</summary>
    internal bool CanRegister { get; set; } = true;

    /// <summary>Gets or sets a value indicating whether the window can be created.</summary>
    internal bool CanCreate { get; set; } = true;

    /// <summary>Gets the number of created windows.</summary>
    internal int CreatedCount { get; private set; }

    /// <summary>Gets the number of destroyed windows.</summary>
    internal int DestroyedCount { get; private set; }

    /// <summary>Gets the number of unregistered window classes.</summary>
    internal int UnregisteredCount { get; private set; }

    /// <summary>Gets the messages that reached the default window procedure.</summary>
    internal List<WindowsMessages> DefaultMessages { get; } = [];

    /// <inheritdoc />
    public void Dispose()
    {
        foreach (var scope in _scopes)
        {
            scope.Dispose();
        }
    }

    /// <summary>Adds a step to the message loop.</summary>
    /// <param name="step">The step to run.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal void Enqueue(Action step) => _steps.Enqueue(step);

    /// <summary>Sends a message to the window procedure.</summary>
    /// <param name="message">The message to send.</param>
    /// <returns>The result of the window procedure.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal nuint Send(WindowsMessages message) => _windowProcedure((nint)WindowHandle, message, 0, 0);

    /// <summary>Runs the oldest message loop that was started, until it is asked to quit or has no steps left.</summary>
    internal void RunMessageLoop()
    {
        _isQuitRequested = false;
        using var operations = MessageLoop.OverrideOperationsForTesting(GetMessage, static (ref Msg message) => GC.KeepAlive(message));
        _loops.Dequeue()();
    }

    /// <summary>Runs the next step as the next message.</summary>
    /// <param name="message">The empty message.</param>
    /// <param name="windowHandle">The window filter.</param>
    /// <param name="minimumMessage">The first message of the filter.</param>
    /// <param name="maximumMessage">The last message of the filter.</param>
    /// <returns>One while there are steps; zero when the loop has to end.</returns>
    private sbyte GetMessage(out Msg message, nint windowHandle, uint minimumMessage, uint maximumMessage)
    {
        message = default;
        if (_isQuitRequested || !_steps.TryDequeue(out var step))
        {
            return 0;
        }

        step();
        return 1;
    }

    /// <summary>Sends a posted message as the next step.</summary>
    /// <param name="windowHandle">The window handle.</param>
    /// <param name="message">The message to send.</param>
    /// <param name="wordParam">The word parameter.</param>
    /// <param name="longParam">The long parameter.</param>
    /// <returns><see langword="true"/>.</returns>
    private bool PostMessage(nint windowHandle, uint message, nint wordParam, nint longParam)
    {
        _steps.Enqueue(() => _ = _windowProcedure(windowHandle, (WindowsMessages)message, wordParam, longParam));
        return true;
    }

    /// <summary>Destroys the window for WM_CLOSE, as Windows does.</summary>
    /// <param name="windowHandle">The window handle.</param>
    /// <param name="message">The message.</param>
    /// <param name="wordParam">The word parameter.</param>
    /// <param name="longParam">The long parameter.</param>
    /// <returns>The fake result.</returns>
    private nuint DefaultWindowProcedure(nint windowHandle, WindowsMessages message, nint wordParam, nint longParam)
    {
        DefaultMessages.Add(message);
        if (message == WindowsMessages.WM_CLOSE)
        {
            DestroyedCount++;
            _ = _windowProcedure(windowHandle, WindowsMessages.WM_DESTROY, wordParam, longParam);
        }

        return DefaultResult;
    }

    /// <summary>Reads the window procedure of the class.</summary>
    /// <param name="windowClass">The native window class.</param>
    /// <returns>The class atom, or zero when the registration fails.</returns>
    private ushort RegisterClass(nint windowClass)
    {
        if (!CanRegister)
        {
            return 0;
        }

        _windowProcedure = Marshal.GetDelegateForFunctionPointer<WndProc>(Marshal.ReadIntPtr(windowClass, WindowProcedureOffset));
        return ClassAtom;
    }

    /// <summary>Counts an unregistered window class.</summary>
    /// <param name="className">The class name.</param>
    /// <param name="instanceHandle">The module handle.</param>
    /// <returns><see langword="true"/>.</returns>
    private bool UnregisterClass(nint className, nint instanceHandle)
    {
        UnregisteredCount++;
        return true;
    }

    /// <summary>Creates the fake window.</summary>
    /// <param name="arguments">The window arguments.</param>
    /// <returns>The window handle, or zero when the creation fails.</returns>
    private nint CreateWindow(SharedMessageWindow.NativeMethods.CreateWindowArguments arguments)
    {
        if (!CanCreate)
        {
            return 0;
        }

        CreatedCount++;
        return (nint)WindowHandle;
    }
}
