// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Windows;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Windows;
#endif

/// <summary>Describes the local time after a change of the clock or the time zone.</summary>
/// <param name="Now">The local time when the change was handled.</param>
/// <param name="TimeZoneId">The identifier of the local time zone.</param>
/// <param name="TimeZoneChanged">Whether the time zone or its offset from UTC is different from the previous one.</param>
[DebuggerDisplay("{Now} in {TimeZoneId}, new zone: {TimeZoneChanged}")]
public readonly record struct SystemTimeChange(DateTimeOffset Now, string TimeZoneId, bool TimeZoneChanged);
