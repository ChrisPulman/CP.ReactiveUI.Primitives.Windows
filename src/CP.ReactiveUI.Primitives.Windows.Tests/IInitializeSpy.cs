// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
#if !NETFRAMEWORK
using System.Runtime.InteropServices.Marshalling;
#endif

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Gets a call from COM before and after the current thread enters or leaves an apartment.</summary>
#if NETFRAMEWORK
[ComImport]
[Guid("00000034-0000-0000-C000-000000000046")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal interface IInitializeSpy
#else
[GeneratedComInterface]
[Guid("00000034-0000-0000-C000-000000000046")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal partial interface IInitializeSpy
#endif
{
    /// <summary>Runs before an initialization.</summary>
    /// <param name="apartment">The requested apartment.</param>
    /// <param name="references">The number of initializations so far.</param>
    /// <returns>The native status, which COM ignores.</returns>
    [PreserveSig]
    int PreInitialize(uint apartment, uint references);

    /// <summary>Runs after an initialization.</summary>
    /// <param name="result">The result of the initialization.</param>
    /// <param name="apartment">The requested apartment.</param>
    /// <param name="references">The number of initializations now.</param>
    /// <returns>The result that the caller of the initialization gets.</returns>
    [PreserveSig]
    int PostInitialize(int result, uint apartment, uint references);

    /// <summary>Runs before a release.</summary>
    /// <param name="references">The number of initializations so far.</param>
    /// <returns>The native status, which COM ignores.</returns>
    [PreserveSig]
    int PreUninitialize(uint references);

    /// <summary>Runs after a release.</summary>
    /// <param name="references">The number of initializations now.</param>
    /// <returns>The native status, which COM ignores.</returns>
    [PreserveSig]
    int PostUninitialize(uint references);
}
