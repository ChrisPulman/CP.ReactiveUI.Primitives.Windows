// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Security;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Security;
#endif

/// <summary>The kinds of credentials that an application can store.</summary>
public enum CredentialKind
{
    /// <summary>No kind. Windows does not store a credential with this value.</summary>
    None = 0,

    /// <summary>A credential that only applications use.</summary>
    Generic = 1,

    /// <summary>A password that Windows sends to a server. Its secret can be written but not read.</summary>
    DomainPassword = 2,
}
