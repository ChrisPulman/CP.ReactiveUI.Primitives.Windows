// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
using CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files;

namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Associations;
#else
using CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files;

namespace CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Associations;
#endif

/// <summary>The places in the registry of the current user where an application registers its associations.</summary>
/// <param name="Classes">The path of the file classes.</param>
/// <param name="Applications">The path below which each application has its own key.</param>
/// <param name="RegisteredApplications">The path of the list of applications.</param>
/// <param name="NotifyChanged">Tells the shell about the change.</param>
internal sealed record AssociationTarget(string Classes, string Applications, string RegisteredApplications, Action NotifyChanged)
{
    /// <summary>Gets the places that Windows reads.</summary>
    internal static AssociationTarget Windows { get; } =
        new(@"Software\Classes", "Software", @"Software\RegisteredApplications", ShellChangeMonitor.NotifyAssociationsChanged);
}
