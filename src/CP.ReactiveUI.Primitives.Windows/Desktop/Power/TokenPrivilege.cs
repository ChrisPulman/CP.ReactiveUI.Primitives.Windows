// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Power;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Power;
#endif

/// <summary>Describes the native TOKEN_PRIVILEGES layout for one privilege, which has four-byte alignment.</summary>
/// <param name="Count">The number of privileges, which is one.</param>
/// <param name="Identifier">The local identifier of the privilege.</param>
/// <param name="Attributes">The requested privilege attributes.</param>
[StructLayout(LayoutKind.Sequential, Pack = sizeof(uint))]
internal readonly record struct TokenPrivilege(uint Count, long Identifier, uint Attributes);
