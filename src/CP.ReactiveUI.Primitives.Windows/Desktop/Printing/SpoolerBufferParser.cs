// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Printing;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Printing;
#endif

/// <summary>Copies the entries of a buffer. Their texts are in the same buffer.</summary>
/// <typeparam name="T">The result type.</typeparam>
/// <param name="buffer">The buffer, or null when there are no entries.</param>
/// <param name="count">The number of entries.</param>
/// <returns>The copy.</returns>
internal unsafe delegate T SpoolerBufferParser<out T>(byte* buffer, uint count);
