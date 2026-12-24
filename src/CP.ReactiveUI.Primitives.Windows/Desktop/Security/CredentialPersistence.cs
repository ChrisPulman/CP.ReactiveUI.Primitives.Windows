// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Security;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Security;
#endif

/// <summary>How long Windows keeps a credential.</summary>
public enum CredentialPersistence
{
    /// <summary>No persistence. Windows does not store a credential with this value.</summary>
    None = 0,

    /// <summary>Until the user signs out.</summary>
    Session = 1,

    /// <summary>On this computer until it is deleted.</summary>
    LocalMachine = 2,

    /// <summary>On this computer and in the roaming profile of the user. Without such a profile this is the same as <see cref="LocalMachine"/>.</summary>
    Enterprise = 3,
}
