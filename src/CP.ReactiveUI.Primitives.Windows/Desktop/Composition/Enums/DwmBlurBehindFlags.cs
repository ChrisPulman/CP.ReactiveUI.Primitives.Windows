// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Composition.Enums;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Composition.Enums;
#endif
/// <summary>Configuration flags for the DwmEnableBlurBehindWindow function.</summary>
[Flags]
public enum DwmBlurBehindFlags
{
    /// <summary>No blur-behind flags are set.</summary>
    None = 0,
    /// <summary>Transparency is enabled.</summary>
    Enable = 1 << 0,
    /// <summary>The blur region is enabled.</summary>
    BlurRegion = 1 << 1,
    /// <summary>The maximized transition is enabled.</summary>
    TransitionMaximized = 1 << 2,
}
