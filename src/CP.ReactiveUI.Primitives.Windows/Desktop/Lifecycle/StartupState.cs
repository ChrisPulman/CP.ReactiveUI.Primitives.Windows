// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Lifecycle;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Lifecycle;
#endif

/// <summary>Describes whether Windows starts an application when the user signs in.</summary>
public enum StartupState
{
    /// <summary>The application is not registered.</summary>
    NotRegistered = 0,

    /// <summary>Windows starts the application at the next sign-in.</summary>
    Enabled = 1,

    /// <summary>The application is registered, but the user turned it off in Task Manager or in the Windows settings.</summary>
    /// <remarks>
    /// Microsoft does not document where Windows stores this choice. The library reads it from the registry key
    /// <c>Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run</c> of the user and never writes to it. Content that it
    /// does not know counts as <see cref="Enabled" />.
    /// </remarks>
    DisabledByUser = 2,
}
