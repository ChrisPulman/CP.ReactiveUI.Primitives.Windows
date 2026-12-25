// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Power;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Power;
#endif

/// <summary>The energy saver mode of Windows 11, version 24H2 and later.</summary>
public enum EnergySaverMode
{
    /// <summary>Energy saver is off.</summary>
    Off = 0,

    /// <summary>Energy saver is on. Save energy where the user hardly notices it.</summary>
    Standard = 1,

    /// <summary>Energy saver is on. Save as much energy as possible.</summary>
    HighSavings = 2,
}
