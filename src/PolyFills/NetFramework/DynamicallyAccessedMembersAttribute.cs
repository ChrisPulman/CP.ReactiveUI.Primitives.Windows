// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#if NETFRAMEWORK
namespace System.Diagnostics.CodeAnalysis;

/// <summary>Declares the members that a trimmed application must preserve on a type.</summary>
[AttributeUsage(AttributeTargets.Parameter | AttributeTargets.GenericParameter)]
internal sealed class DynamicallyAccessedMembersAttribute : Attribute
{
    /// <summary>Initializes a new instance of the <see cref="DynamicallyAccessedMembersAttribute"/> class.</summary>
    /// <param name="memberTypes">The member kinds to preserve.</param>
    public DynamicallyAccessedMembersAttribute(DynamicallyAccessedMemberTypes memberTypes) => MemberTypes = memberTypes;

    /// <summary>Gets the member kinds to preserve.</summary>
    public DynamicallyAccessedMemberTypes MemberTypes { get; }
}
#endif
