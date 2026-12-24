// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Composition.Enums;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Composition.Enums;
#endif

/// <summary>Defines the materials that Windows 11 can draw behind a window.</summary>
public enum DwmSystemBackdropType
{
    /// <summary>Windows decides, and can draw no material.</summary>
    Auto = 0,

    /// <summary>Windows draws no material.</summary>
    None = 1,

    /// <summary>The material for a window that lives long, which is Mica.</summary>
    MainWindow = 2,

    /// <summary>The material for a window that is open for a short time, which is Desktop Acrylic.</summary>
    TransientWindow = 3,

    /// <summary>The material for a window with tabs in its title bar, which is Mica Alt.</summary>
    TabbedWindow = 4,
}
