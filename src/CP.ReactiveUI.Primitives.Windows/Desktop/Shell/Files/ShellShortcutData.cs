// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files;
#endif

/// <summary>The values of a shortcut file. A text is empty when the file has no value.</summary>
internal sealed record ShellShortcutData
{
    /// <summary>Gets the target without expanded environment variables.</summary>
    internal string TargetPath { get; init; } = string.Empty;

    /// <summary>Gets the command-line arguments.</summary>
    internal string Arguments { get; init; } = string.Empty;

    /// <summary>Gets the working folder.</summary>
    internal string WorkingDirectory { get; init; } = string.Empty;

    /// <summary>Gets the description.</summary>
    internal string Description { get; init; } = string.Empty;

    /// <summary>Gets the file that contains the icon.</summary>
    internal string IconPath { get; init; } = string.Empty;

    /// <summary>Gets the index of the icon in its file, or the negative resource identifier.</summary>
    internal int IconIndex { get; init; }

    /// <summary>Gets how the window of the program is shown.</summary>
    internal ShowWindowCommands WindowState { get; init; } = ShowWindowCommands.Normal;

    /// <summary>Gets the Application User Model ID.</summary>
    internal string ApplicationUserModelId { get; init; } = string.Empty;

    /// <summary>Gets a value indicating whether the program starts with administrator rights.</summary>
    internal bool RunsAsAdministrator { get; init; }
}
