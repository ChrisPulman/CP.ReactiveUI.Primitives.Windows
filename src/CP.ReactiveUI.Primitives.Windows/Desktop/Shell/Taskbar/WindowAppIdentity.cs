// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Taskbar;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Taskbar;
#endif

/// <summary>Describes how the taskbar treats a window as an application of its own.</summary>
[System.Diagnostics.DebuggerDisplay("{ApplicationId}")]
public sealed class WindowAppIdentity
{
    /// <summary>Initializes a new instance of the <see cref="WindowAppIdentity" /> class.</summary>
    /// <param name="applicationId">The Application User Model ID in the form Company.Product.SubProduct.Version, without white space.</param>
    /// <exception cref="ArgumentNullException"><paramref name="applicationId"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">
    /// <paramref name="applicationId"/> is empty, has white space, or is longer than <see cref="AppUserModelId.MaximumLength"/>.
    /// </exception>
    public WindowAppIdentity(string applicationId)
    {
        AppUserModelIdRule.Validate(applicationId, nameof(applicationId));
        ApplicationId = applicationId;
    }

    /// <summary>Gets the Application User Model ID.</summary>
    public string ApplicationId { get; }

    /// <summary>
    /// Gets the command line that a click on the pinned window starts, with quotation marks around a path that has spaces.
    /// Windows needs <see cref="RelaunchDisplayName" /> too.
    /// </summary>
    public string? RelaunchCommand { get; init; }

    /// <summary>Gets the name of the pinned window, as text or as a resource such as "@C:\App\App.exe,-101". Windows needs <see cref="RelaunchCommand" /> too.</summary>
    public string? RelaunchDisplayName { get; init; }

    /// <summary>Gets the icon of the pinned window, such as "C:\App\App.exe,-128". Windows uses it only together with a relaunch command.</summary>
    public string? RelaunchIcon { get; init; }

    /// <summary>Gets a value indicating whether the user cannot pin the window. Windows then ignores the relaunch information.</summary>
    public bool PreventsPinning { get; init; }
}
