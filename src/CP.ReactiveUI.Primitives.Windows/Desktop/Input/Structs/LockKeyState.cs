// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Structs;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Input.Structs;
#endif

/// <summary>The state of the lock keys.</summary>
/// <param name="CapsLock">Whether Caps Lock is on.</param>
/// <param name="NumLock">Whether Num Lock is on.</param>
/// <param name="ScrollLock">Whether Scroll Lock is on.</param>
[System.Diagnostics.DebuggerDisplay("CapsLock = {CapsLock}, NumLock = {NumLock}, ScrollLock = {ScrollLock}")]
public readonly record struct LockKeyState(bool CapsLock, bool NumLock, bool ScrollLock);
