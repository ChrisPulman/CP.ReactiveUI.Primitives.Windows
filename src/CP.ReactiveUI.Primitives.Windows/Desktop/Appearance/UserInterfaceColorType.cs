// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Appearance;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Appearance;
#endif

/// <summary>Defines the values of Windows.UI.ViewManagement.UIColorType that this library reads.</summary>
internal enum UserInterfaceColorType
{
    /// <summary>The darkest accent color.</summary>
    AccentDark3 = 2,

    /// <summary>The darker accent color.</summary>
    AccentDark2 = 3,

    /// <summary>The dark accent color.</summary>
    AccentDark1 = 4,

    /// <summary>The accent color.</summary>
    Accent = 5,

    /// <summary>The light accent color.</summary>
    AccentLight1 = 6,

    /// <summary>The lighter accent color.</summary>
    AccentLight2 = 7,

    /// <summary>The lightest accent color.</summary>
    AccentLight3 = 8,
}
