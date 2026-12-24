// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Messaging;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Messaging;
#endif

/// <summary>Reads the current value of a watched object.</summary>
/// <typeparam name="T">The value type.</typeparam>
/// <param name="value">Receives the current value.</param>
/// <returns><see langword="false"/> when the watched object no longer exists, which completes the stream.</returns>
internal delegate bool SnapshotReader<T>(out T value);
