// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

using global::Windows.Win32.UI.Input.Pointer;

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Pointers;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Input.Pointers;
#endif

/// <summary>The native operations that read pointers.</summary>
/// <param name="GetInfo">Reads the information that all pointers have.</param>
/// <param name="GetPenInfo">Reads the information of a pen.</param>
/// <param name="GetTouchInfo">Reads the information of a touch contact.</param>
internal sealed record PointerOperations(
    PointerInfoReader<POINTER_INFO> GetInfo,
    PointerInfoReader<POINTER_PEN_INFO> GetPenInfo,
    PointerInfoReader<POINTER_TOUCH_INFO> GetTouchInfo);
