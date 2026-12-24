// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring;
#endif

/// <summary>The outcome of waiting for one WMI row.</summary>
/// <param name="Status">Why the wait ended.</param>
/// <param name="Row">The detached row, which is set only for <see cref="WmiReadStatus.Row"/>.</param>
internal readonly record struct WmiRead(WmiReadStatus Status, WmiRow? Row = null);
