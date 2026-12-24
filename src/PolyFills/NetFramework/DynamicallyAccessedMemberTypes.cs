// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#if NETFRAMEWORK
namespace System.Diagnostics.CodeAnalysis;

/// <summary>Lists the member kinds a <see cref="DynamicallyAccessedMembersAttribute"/> can preserve.</summary>
[Flags]
internal enum DynamicallyAccessedMemberTypes
{
    /// <summary>No members are preserved.</summary>
    None = 0,

    /// <summary>The public constructors are preserved.</summary>
    PublicConstructors = 1 << 1,

    /// <summary>The non-public constructors are preserved.</summary>
    NonPublicConstructors = 1 << 2,

    /// <summary>The implemented interfaces are preserved.</summary>
    Interfaces = 1 << 13,
}
#endif
