// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Pointers;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Input.Pointers;
#endif

/// <summary>Reads the information about a pointer for the message that the calling thread handles.</summary>
/// <typeparam name="T">The native structure.</typeparam>
/// <param name="pointerId">The pointer identifier.</param>
/// <param name="information">The information.</param>
/// <returns><see langword="true"/> on success.</returns>
internal delegate bool PointerInfoReader<T>(uint pointerId, out T information);
