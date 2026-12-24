// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Printing;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Printing;
#endif

/// <summary>The native structure SYSTEMTIME (16 bytes).</summary>
/// <param name="Year">The year, or zero when the time is not set.</param>
/// <param name="Month">The month.</param>
/// <param name="DayOfWeek">The day of the week.</param>
/// <param name="Day">The day.</param>
/// <param name="Hour">The hour.</param>
/// <param name="Minute">The minute.</param>
/// <param name="Second">The second.</param>
/// <param name="Milliseconds">The milliseconds.</param>
[StructLayout(LayoutKind.Sequential)]
internal readonly record struct PrinterSystemTime(
    ushort Year,
    ushort Month,
    ushort DayOfWeek,
    ushort Day,
    ushort Hour,
    ushort Minute,
    ushort Second,
    ushort Milliseconds);
