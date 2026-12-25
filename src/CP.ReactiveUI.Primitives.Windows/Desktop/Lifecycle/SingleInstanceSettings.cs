// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Lifecycle;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Lifecycle;
#endif

/// <summary>Holds the times and the native call of a <see cref="SingleInstance" />, which tests replace.</summary>
/// <param name="Timeout">How long a later start waits for the answer of the running instance.</param>
/// <param name="ConnectionTimeout">How long the running instance waits for one later start.</param>
/// <param name="Time">The clock for <paramref name="ConnectionTimeout" />.</param>
/// <param name="AllowForeground">Allows a process to bring its windows to the front.</param>
internal sealed record SingleInstanceSettings(TimeSpan Timeout, TimeSpan ConnectionTimeout, TimeProvider Time, Func<uint, bool> AllowForeground);
