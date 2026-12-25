// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Keyboard;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Input.Keyboard;
#endif

/// <summary>The native operations of a hot key registration.</summary>
/// <param name="Register">Registers a hot key for a window, an identifier, modifiers and a key, on the thread of the window.</param>
/// <param name="Unregister">Releases the hot key of a window and an identifier, on the thread of the window.</param>
/// <param name="Post">Posts a message with an identifier to a window.</param>
/// <param name="SynchronizeMessage">The private message that asks the thread of the window to register or release the hot key.</param>
internal sealed record HotKeyOperations(
    Func<nint, int, uint, uint, bool> Register,
    Func<nint, int, bool> Unregister,
    Func<nint, uint, int, bool> Post,
    uint SynchronizeMessage);
