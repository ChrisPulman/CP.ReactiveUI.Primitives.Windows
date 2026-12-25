// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Appearance;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Appearance;
#endif

/// <summary>Defines the color modes that a user selects in the personalization settings.</summary>
public enum WindowsColorMode
{
    /// <summary>Dark text on a light background.</summary>
    Light = 0,

    /// <summary>Light text on a dark background.</summary>
    Dark = 1,
}
