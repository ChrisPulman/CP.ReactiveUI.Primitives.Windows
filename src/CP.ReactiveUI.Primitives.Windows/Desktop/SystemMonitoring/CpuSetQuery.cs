// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring;
#endif

/// <summary>Reads the native CPU-set records.</summary>
/// <param name="buffer">The destination, which is empty for a size query.</param>
/// <param name="length">Receives the required or written length in bytes.</param>
/// <param name="error">Receives the Windows error code of a failed call.</param>
/// <returns><see langword="true"/> when the records fit into the buffer.</returns>
internal delegate bool CpuSetQuery(Span<byte> buffer, out uint length, out int error);
