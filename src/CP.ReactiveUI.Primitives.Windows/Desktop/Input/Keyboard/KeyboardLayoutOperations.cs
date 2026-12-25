// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Keyboard;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Input.Keyboard;
#endif

/// <summary>The native operations for keyboard layouts.</summary>
/// <param name="GetForegroundThread">Gets the thread of the foreground window, or zero.</param>
/// <param name="GetLayout">Gets the input locale identifier of a thread, or zero.</param>
/// <param name="GetInstalledLayouts">Gets the installed input locale identifiers.</param>
internal sealed record KeyboardLayoutOperations(Func<uint> GetForegroundThread, Func<uint, long> GetLayout, Func<long[]> GetInstalledLayouts);
