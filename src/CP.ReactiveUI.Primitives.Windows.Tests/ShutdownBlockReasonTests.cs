// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Forms;

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Tests for the reason that Windows shows while an application refuses the end of the session.</summary>
public sealed class ShutdownBlockReasonTests
{
    /// <summary>The first reason.</summary>
    private const string Reason = "A document is not saved.";

    /// <summary>Another reason, which is shorter than the first one.</summary>
    private const string OtherReason = "A disc is written.";

    /// <summary>The native error code for access denied, which Windows reports to a thread that did not create the window.</summary>
    private const int AccessDenied = 5;

    /// <summary>The handle of the test window.</summary>
    private static readonly IntPtr _window = new(Ten);

    /// <summary>The handle of another test window.</summary>
    private static readonly IntPtr _otherWindow = new(Twelve);

    /// <summary>Verifies a reason belongs to its window until the first disposal, and that a second disposal does nothing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Create_SetsTheReasonUntilItIsDisposedAsync()
    {
        var windows = new FakeWindows();
        using var installed = windows.Install();
        using var otherRegistration = ShutdownBlockReason.Create(_otherWindow, OtherReason);
        var registration = ShutdownBlockReason.Create(_window, Reason);
        var reason = ShutdownBlockReason.Query(_window);

        registration.Dispose();
        var removals = windows.Removals;
        registration.Dispose();

        await Assert.That(reason).IsEqualTo(Reason);
        await Assert.That(ShutdownBlockReason.Query(_window)).IsNull();
        await Assert.That(ShutdownBlockReason.Query(_otherWindow)).IsEqualTo(OtherReason);
        await Assert.That(windows.Removals).IsEqualTo(removals);
    }

    /// <summary>Verifies a new reason replaces the earlier one, and stays when the result of the earlier call is disposed.</summary>
    /// <param name="laterReason">The later reason, which can have the same text.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(OtherReason)]
    [Arguments(Reason)]
    public async Task LaterReason_StaysWhenTheEarlierOneIsDisposedAsync(string laterReason)
    {
        using var installed = new FakeWindows().Install();
        var earlier = ShutdownBlockReason.Create(_window, Reason);
        var later = ShutdownBlockReason.Create(_window, laterReason);

        earlier.Dispose();
        await Assert.That(ShutdownBlockReason.Query(_window)).IsEqualTo(laterReason);

        later.Dispose();
        await Assert.That(ShutdownBlockReason.Query(_window)).IsNull();
    }

    /// <summary>Verifies calls that Windows refuses: the earlier reason stays, and its result can still remove it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task RefusedCalls_KeepTheEarlierReasonAsync()
    {
        var windows = new FakeWindows();
        using var installed = windows.Install();
        var registration = ShutdownBlockReason.Create(_window, Reason);

        windows.IsRefused = true;
        await Assert.That(static () => _ = ShutdownBlockReason.Create(_window, OtherReason)).Throws<Win32Exception>();
        await Assert.That(ShutdownBlockReason.Query(_window)).IsNull();

        windows.IsRefused = false;
        await Assert.That(ShutdownBlockReason.Query(_window)).IsEqualTo(Reason);
        registration.Dispose();
        await Assert.That(ShutdownBlockReason.Query(_window)).IsNull();
    }

    /// <summary>Verifies disposal does not throw when Windows refuses to remove the reason.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task RefusedRemoval_DoesNotThrowAsync()
    {
        var windows = new FakeWindows();
        using var installed = windows.Install();
        var registration = ShutdownBlockReason.Create(_window, Reason);

        windows.IsRefused = true;
        registration.Dispose();
        windows.IsRefused = false;

        await Assert.That(ShutdownBlockReason.Query(_window)).IsEqualTo(Reason);
    }

    /// <summary>Verifies the reason is complete whether or not Windows counts the null character at its end.</summary>
    /// <param name="isTerminatorCounted">A value indicating whether the reported length includes the null character.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task Query_ReturnsTheCompleteReasonAsync(bool isTerminatorCounted)
    {
        using var installed = new FakeWindows { IsTerminatorCounted = isTerminatorCounted }.Install();
        using var registration = ShutdownBlockReason.Create(_window, Reason);

        await Assert.That(ShutdownBlockReason.Query(_window)).IsEqualTo(Reason);
        await Assert.That(ShutdownBlockReason.Query(_otherWindow)).IsNull();
    }

    /// <summary>Verifies a missing text is rejected before Windows is called.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Create_RejectsMissingTextAsync()
    {
        var windows = new FakeWindows();
        using var installed = windows.Install();

        await Assert.That(static () => _ = ShutdownBlockReason.Create(_window, null)).ThrowsExactly<ArgumentNullException>();
        await Assert.That(static () => _ = ShutdownBlockReason.Create(_window, string.Empty)).ThrowsExactly<ArgumentException>();
        await Assert.That(static () => _ = ShutdownBlockReason.Create(_window, " ")).ThrowsExactly<ArgumentException>();
        await Assert.That(windows.Removals).IsEqualTo(Zero);
    }

    /// <summary>
    /// Verifies the functions of Windows with a real window: the newest reason stays until it is disposed. All calls run on the thread that
    /// created the window.
    /// </summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task NativeWindow_KeepsTheNewestReasonUntilItIsDisposedAsync()
    {
        List<string> reasons = [];
        TestWindow window = new();
        try
        {
            reasons.Add(ShutdownBlockReason.Query(window.Handle));
            var earlier = ShutdownBlockReason.Create(window.Handle, Reason);
            reasons.Add(ShutdownBlockReason.Query(window.Handle));
            var later = ShutdownBlockReason.Create(window.Handle, OtherReason);
            earlier.Dispose();
            reasons.Add(ShutdownBlockReason.Query(window.Handle));
            later.Dispose();
            reasons.Add(ShutdownBlockReason.Query(window.Handle));
        }
        finally
        {
            window.DestroyHandle();
        }

        await Assert.That(reasons[Zero]).IsNull();
        await Assert.That(reasons[One]).IsEqualTo(Reason);
        await Assert.That(reasons[Two]).IsEqualTo(OtherReason);
        await Assert.That(reasons[Three]).IsNull();
    }

    /// <summary>Verifies Windows refuses a thread that did not create the window, and that the exception has its error code.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task NativeWindow_OfAnotherThread_IsRefusedAsync()
    {
        TestWindow window = new();
        try
        {
            var handle = window.Handle;

            var error = await Assert.That(() => Task.Run(() => _ = ShutdownBlockReason.Create(handle, Reason))).Throws<Win32Exception>();

            await Assert.That(error.NativeErrorCode).IsEqualTo(AccessDenied);
        }
        finally
        {
            window.DestroyHandle();
        }
    }

    /// <summary>A window without content.</summary>
    private sealed class TestWindow : NativeWindow
    {
        /// <summary>Initializes a new instance of the <see cref="TestWindow"/> class.</summary>
        internal TestWindow() => CreateHandle(new());
    }

    /// <summary>Keeps the reasons of windows as Windows documents it, and refuses a second reason for a window.</summary>
    private sealed class FakeWindows
    {
        /// <summary>The reason of each window.</summary>
        private readonly Dictionary<IntPtr, string> _reasons = [];

        /// <summary>Gets a value indicating whether the reported length includes the null character.</summary>
        internal bool IsTerminatorCounted { get; init; } = true;

        /// <summary>Gets or sets a value indicating whether every call is refused, as on a thread that did not create the window.</summary>
        internal bool IsRefused { get; set; }

        /// <summary>Gets the number of calls that remove a reason.</summary>
        internal int Removals { get; private set; }

        /// <summary>Replaces the functions of Windows.</summary>
        /// <returns>A scope that restores the functions.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal IDisposable Install() => ShutdownBlockReason.OverrideOperationsForTesting(Create, Query, Destroy);

        /// <summary>Sets a reason.</summary>
        /// <param name="windowHandle">The window handle.</param>
        /// <param name="reason">The reason.</param>
        /// <returns><see langword="true"/> when the window had no reason.</returns>
        private bool Create(IntPtr windowHandle, string reason)
        {
            if (IsRefused || _reasons.ContainsKey(windowHandle))
            {
                return false;
            }

            _reasons.Add(windowHandle, reason);
            return true;
        }

        /// <summary>Copies a reason to a buffer that is large enough.</summary>
        /// <param name="windowHandle">The window handle.</param>
        /// <param name="buffer">The buffer, or an empty array to get only the length.</param>
        /// <returns>The length of the reason, or the length of the buffer when the call is refused.</returns>
        private int Query(IntPtr windowHandle, char[] buffer)
        {
            if (IsRefused || !_reasons.TryGetValue(windowHandle, out var reason))
            {
                return buffer.Length;
            }

            if (buffer.Length > reason.Length)
            {
                reason.CopyTo(Zero, buffer, Zero, reason.Length);
            }

            return IsTerminatorCounted ? checked(reason.Length + One) : reason.Length;
        }

        /// <summary>Removes a reason.</summary>
        /// <param name="windowHandle">The window handle.</param>
        /// <returns><see langword="true"/> when the call is not refused.</returns>
        private bool Destroy(IntPtr windowHandle)
        {
            Removals++;
            if (IsRefused)
            {
                return false;
            }

            _ = _reasons.Remove(windowHandle);
            return true;
        }
    }
}
