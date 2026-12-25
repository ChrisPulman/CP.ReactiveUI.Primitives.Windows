// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Security;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Security;
#endif

/// <summary>Provides the functions of Windows Security Center.</summary>
internal interface ISecurityCenterApi
{
    /// <summary>Gets the health of a security category.</summary>
    /// <param name="provider">The WSC_SECURITY_PROVIDER value.</param>
    /// <returns>The health, or null when Security Center does not answer.</returns>
    int? GetHealth(uint provider);

    /// <summary>Registers for changes.</summary>
    /// <param name="changed">Called after each change on a thread of Windows. It must return quickly.</param>
    /// <returns>The registration, or null when Windows has no Security Center.</returns>
    IDisposable? Register(Action changed);
}
