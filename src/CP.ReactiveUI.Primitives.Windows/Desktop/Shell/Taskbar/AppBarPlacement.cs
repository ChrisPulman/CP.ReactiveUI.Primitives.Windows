// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using CP.ReactiveUI.Primitives.Windows.Native.UserInterface.Structs;

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Taskbar;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Taskbar;
#endif

/// <summary>Describes where Windows placed an app bar.</summary>
/// <param name="Bounds">The bounds in physical pixels, which other windows leave free when they are maximized.</param>
/// <param name="IsFullScreenAppOpen">Whether another application uses the complete display, so that the app bar is behind it.</param>
[DebuggerDisplay("{Bounds}, full screen: {IsFullScreenAppOpen}")]
public sealed record AppBarPlacement(NativeRect Bounds, bool IsFullScreenAppOpen);
