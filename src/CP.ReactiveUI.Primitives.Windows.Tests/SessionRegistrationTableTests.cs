// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using TUnit.Assertions.Enums;

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Verifies the shared registrations for session notifications.</summary>
public sealed class SessionRegistrationTableTests
{
    /// <summary>The window of the tests.</summary>
    private const nint Window = 42;

    /// <summary>The scope for the session of the window.</summary>
    private const int ThisSession = 0;

    /// <summary>The scope for all sessions.</summary>
    private const int AllSessions = 1;

    /// <summary>The recorded release.</summary>
    private const string Release = "release";

    /// <summary>The recorded registration for all sessions.</summary>
    private const string RegisterAll = "register 1";

    /// <summary>The recorded registration for the session of the window.</summary>
    private const string RegisterThis = "register 0";

    /// <summary>Verifies listeners share a registration, a wider scope replaces it, and the last listener releases it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Register_WiderScope_ReplacesTheRegistrationAsync()
    {
        var native = new FakeRegistration();
        var table = new SessionRegistrationTable(native.Register, native.Unregister);

        await Assert.That(table.Register(Window, ThisSession)).IsTrue();
        await Assert.That(table.Register(Window, ThisSession)).IsTrue();
        await Assert.That(native.Calls).IsEquivalentTo([RegisterThis], CollectionOrdering.Matching);

        await Assert.That(table.Register(Window, AllSessions)).IsTrue();
        await Assert.That(table.Register(Window, ThisSession)).IsTrue();
        await Assert.That(table.Register(Window, AllSessions)).IsTrue();
        await Assert.That(native.Calls).IsEquivalentTo([RegisterThis, Release, RegisterAll], CollectionOrdering.Matching);

        await Assert.That(table.Unregister(Window)).IsTrue();
        await Assert.That(table.Unregister(Window)).IsTrue();
        await Assert.That(table.Unregister(Window)).IsTrue();
        await Assert.That(table.Unregister(Window)).IsTrue();
        await Assert.That(native.Calls.Count).IsEqualTo(Three);
        await Assert.That(table.Unregister(Window)).IsTrue();
        await Assert.That(native.Calls.Count).IsEqualTo(Four);
        await Assert.That(table.Unregister(Window)).IsFalse();
        await Assert.That(native.Calls.Count).IsEqualTo(Four);
    }

    /// <summary>Verifies a refused registration leaves no entry.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Register_RefusedWindow_IsNotRegisteredAsync()
    {
        var native = new FakeRegistration { AcceptedCalls = 0 };
        var table = new SessionRegistrationTable(native.Register, native.Unregister);

        await Assert.That(table.Register(Window, ThisSession)).IsFalse();
        await Assert.That(table.Unregister(Window)).IsFalse();
        await Assert.That(native.Calls).IsEquivalentTo([RegisterThis], CollectionOrdering.Matching);
    }

    /// <summary>Verifies a refused wider scope restores the old registration.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Register_RefusedWiderScope_RestoresTheOldOneAsync()
    {
        var native = new FakeRegistration { RefusedScope = AllSessions };
        var table = new SessionRegistrationTable(native.Register, native.Unregister);
        _ = table.Register(Window, ThisSession);

        var failure = await Assert.That(() => table.Register(Window, AllSessions)).ThrowsExactly<InvalidOperationException>();
        await Assert.That(failure!.InnerException).IsTypeOf<Win32Exception>();
        await Assert.That(native.Calls).IsEquivalentTo([RegisterThis, Release, RegisterAll, RegisterThis], CollectionOrdering.Matching);
        await Assert.That(table.Unregister(Window)).IsTrue();
        await Assert.That(table.Unregister(Window)).IsFalse();
    }

    /// <summary>Verifies a window that cannot be registered again has no entry.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Register_RefusedRestore_RemovesTheWindowAsync()
    {
        var native = new FakeRegistration { AcceptedCalls = One };
        var table = new SessionRegistrationTable(native.Register, native.Unregister);
        _ = table.Register(Window, ThisSession);

        await Assert.That(() => table.Register(Window, AllSessions)).ThrowsExactly<InvalidOperationException>();
        await Assert.That(table.Unregister(Window)).IsFalse();
    }

    /// <summary>Records the native calls.</summary>
    private sealed class FakeRegistration
    {
        /// <summary>Gets the recorded calls.</summary>
        internal List<string> Calls { get; } = [];

        /// <summary>Gets or sets the number of registrations that succeed.</summary>
        internal int AcceptedCalls { get; set; } = int.MaxValue;

        /// <summary>Gets the scope that is refused.</summary>
        internal int RefusedScope { get; init; } = -1;

        /// <summary>Records a registration.</summary>
        /// <param name="windowHandle">The window.</param>
        /// <param name="flags">The scope.</param>
        /// <returns>Whether the registration succeeds.</returns>
        internal bool Register(IntPtr windowHandle, int flags)
        {
            Calls.Add($"register {flags}");
            AcceptedCalls--;
            return windowHandle == Window && AcceptedCalls >= 0 && flags != RefusedScope;
        }

        /// <summary>Records a release.</summary>
        /// <param name="windowHandle">The window.</param>
        /// <returns>Whether the window is known.</returns>
        internal bool Unregister(IntPtr windowHandle)
        {
            Calls.Add(Release);
            return windowHandle == Window;
        }
    }
}
