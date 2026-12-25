// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Taskbar;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Taskbar;
#endif

/// <summary>Flashes a window, or stops it.</summary>
/// <param name="windowHandle">The handle of the window.</param>
/// <param name="flags">The FLASHW flags.</param>
/// <param name="count">The number of flashes.</param>
/// <param name="interval">The time between two flashes in milliseconds, or zero for the blink rate of the cursor.</param>
internal delegate void FlashWindowOperation(IntPtr windowHandle, uint flags, uint count, uint interval);
