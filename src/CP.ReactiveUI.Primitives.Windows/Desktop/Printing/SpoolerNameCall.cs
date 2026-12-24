// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Printing;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Printing;
#endif

/// <summary>Calls a spooler function that writes a name.</summary>
/// <param name="buffer">The buffer, or null when its length is zero.</param>
/// <param name="length">The length of the buffer in characters. It receives the needed length when the buffer is too small.</param>
/// <returns>The Windows error, or zero.</returns>
internal unsafe delegate int SpoolerNameCall(char* buffer, ref uint length);
