// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Enums;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Input.Enums;
#endif

/// <summary>What caused an application command.</summary>
public enum AppCommandSource
{
    /// <summary>A key.</summary>
    Keyboard = 0,

    /// <summary>A mouse button.</summary>
    Mouse = 1,

    /// <summary>A device that Windows does not know, which can be a mouse or a keyboard.</summary>
    Unknown = 2,
}
