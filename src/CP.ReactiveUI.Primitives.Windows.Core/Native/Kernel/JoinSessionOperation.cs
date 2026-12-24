// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace CP.ReactiveUI.Primitives.Windows.Native.Kernel;

/// <summary>Joins an existing Restart Manager session.</summary>
/// <param name="sessionHandle">Receives the session handle.</param>
/// <param name="sessionKey">The key of the session to join.</param>
/// <returns>The native result code.</returns>
internal delegate int JoinSessionOperation(out int sessionHandle, string sessionKey);
