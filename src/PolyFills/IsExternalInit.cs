// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#if NETFRAMEWORK
namespace System.Runtime.CompilerServices;

/// <summary>Enables init-only members on target frameworks that do not provide this compiler type.</summary>
internal sealed class IsExternalInit
{
    /// <summary>Initializes a new instance of the <see cref="IsExternalInit"/> class.</summary>
    internal IsExternalInit()
    {
    }
}
#endif
