// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#nullable enable

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Fills a native structure whose memory is empty.</summary>
/// <typeparam name="T">The type of the structure.</typeparam>
/// <param name="value">The structure.</param>
internal unsafe delegate void WirelessFill<T>(T* value)
    where T : unmanaged;
