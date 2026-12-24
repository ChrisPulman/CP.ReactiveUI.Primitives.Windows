// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Security;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Security;
#endif

/// <summary>Registers a callback at Security Center.</summary>
/// <param name="callback">The address of the callback.</param>
/// <param name="context">The value that the callback receives.</param>
/// <param name="registration">Receives the registration.</param>
/// <returns>The HRESULT.</returns>
internal delegate int SecurityCenterRegister(nint callback, nint context, out nint registration);
