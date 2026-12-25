// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Printing;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Printing;
#endif

/// <summary>Calls a spooler function that fills a buffer.</summary>
/// <param name="buffer">The buffer, or null when its size is zero.</param>
/// <param name="size">The size of the buffer in bytes.</param>
/// <param name="needed">Receives the needed size when the buffer is too small.</param>
/// <param name="count">Receives the number of entries.</param>
/// <returns>The Windows error, or zero.</returns>
internal unsafe delegate int SpoolerBufferCall(byte* buffer, uint size, out uint needed, out uint count);
