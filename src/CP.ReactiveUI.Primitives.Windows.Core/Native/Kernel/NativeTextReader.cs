// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace CP.ReactiveUI.Primitives.Windows.Native.Kernel;

/// <summary>Fills a character buffer from a native function.</summary>
/// <param name="buffer">The buffer that receives the text.</param>
/// <param name="capacity">The buffer capacity in characters.</param>
/// <returns>The number of copied characters, or zero when the native function fails.</returns>
internal unsafe delegate int NativeTextReader(char* buffer, int capacity);
