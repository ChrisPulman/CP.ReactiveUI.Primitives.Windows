// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Display;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Display;
#endif

/// <summary>Describes one active source-to-target display connection, including mirrored connections.</summary>
/// <param name="SourceAdapterId">The source adapter locally unique identifier.</param>
/// <param name="SourceId">The source identifier on its adapter.</param>
/// <param name="TargetAdapterId">The target adapter locally unique identifier.</param>
/// <param name="TargetId">The target identifier on its adapter.</param>
/// <param name="SourceDeviceName">The GDI source device name.</param>
/// <param name="TargetFriendlyName">The monitor friendly name, which may be empty.</param>
/// <param name="TargetDevicePath">The monitor device interface path.</param>
/// <param name="RefreshRateNumerator">The exact refresh rate numerator.</param>
/// <param name="RefreshRateDenominator">The exact refresh rate denominator, or zero when unspecified.</param>
/// <param name="Rotation">The clockwise target rotation.</param>
/// <param name="OutputTechnology">The Windows DISPLAYCONFIG_VIDEO_OUTPUT_TECHNOLOGY value; unknown values are preserved.</param>
[DebuggerDisplay("{SourceDeviceName,nq} -> {TargetFriendlyName,nq} ({RefreshRateNumerator}/{RefreshRateDenominator} Hz)")]
public sealed record DisplayPath(
    long SourceAdapterId,
    uint SourceId,
    long TargetAdapterId,
    uint TargetId,
    string SourceDeviceName,
    string TargetFriendlyName,
    string TargetDevicePath,
    uint RefreshRateNumerator,
    uint RefreshRateDenominator,
    DisplayRotation Rotation,
    int OutputTechnology);
