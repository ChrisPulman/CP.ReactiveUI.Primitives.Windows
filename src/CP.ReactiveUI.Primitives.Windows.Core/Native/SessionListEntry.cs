// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

namespace CP.ReactiveUI.Primitives.Windows.Native;

/// <summary>One entry of the session list.</summary>
/// <param name="SessionId">The session identifier.</param>
/// <param name="State">The WTS_CONNECTSTATE_CLASS value.</param>
/// <param name="Name">The session name, or null.</param>
/// <param name="UserName">The signed-in user, or null.</param>
/// <param name="DomainName">The domain or computer of the user, or null.</param>
internal readonly record struct SessionListEntry(uint SessionId, int State, string? Name, string? UserName, string? DomainName);
