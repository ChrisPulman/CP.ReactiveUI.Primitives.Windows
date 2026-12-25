// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using CP.ReactiveUI.Primitives.Windows.Native.Kernel;
#if REACTIVE_SHIM
using CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Processes;
#else
using CP.ReactiveUI.Primitives.Windows.Desktop.Processes;
#endif

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Taskbar;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Taskbar;
#endif

/// <summary>Describes a command in a jump list.</summary>
[System.Diagnostics.DebuggerDisplay("{Title}: {ApplicationPath} {Arguments}")]
public sealed class JumpListItem
{
    /// <summary>Initializes a new instance of the <see cref="JumpListItem" /> class that starts the program of this process.</summary>
    /// <param name="title">The text of the item.</param>
    /// <param name="arguments">
    /// The command line arguments as one text, which can be empty. Put a value with spaces between quotation marks, or build the text with
    /// <see cref="CommandLineArguments.Join(string[])"/>.
    /// </param>
    /// <exception cref="ArgumentNullException">A parameter is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="title"/> is empty, or a text contains a null character.</exception>
    public JumpListItem(string title, string arguments)
        : this(title, arguments, GetProcessPath())
    {
    }

    /// <summary>Initializes a new instance of the <see cref="JumpListItem" /> class that starts a program.</summary>
    /// <param name="title">The text of the item.</param>
    /// <param name="arguments">
    /// The command line arguments as one text, which can be empty. Put a value with spaces between quotation marks, or build the text with
    /// <see cref="CommandLineArguments.Join(string[])"/>.
    /// </param>
    /// <param name="applicationPath">The full path of the program.</param>
    /// <exception cref="ArgumentNullException">A parameter is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="title"/> or <paramref name="applicationPath"/> is empty, or a text contains a null character.</exception>
    public JumpListItem(string title, string arguments, string applicationPath)
    {
        Throw.IfNullOrEmpty(title, nameof(title));
        Throw.IfNull(arguments, nameof(arguments));
        Throw.IfNullOrEmpty(applicationPath, nameof(applicationPath));
        ShellPath.ThrowIfCut(title, nameof(title));
        ShellPath.ThrowIfCut(arguments, nameof(arguments));
        ShellPath.ThrowIfCut(applicationPath, nameof(applicationPath));
        Title = title;
        Arguments = arguments;
        ApplicationPath = applicationPath;
    }

    /// <summary>Initializes a new instance of the <see cref="JumpListItem" /> class that is the separator.</summary>
    private JumpListItem()
    {
        Title = string.Empty;
        Arguments = string.Empty;
        ApplicationPath = string.Empty;
    }

    /// <summary>Gets a line that separates groups of tasks. It is not valid in a category.</summary>
    public static JumpListItem Separator { get; } = new();

    /// <summary>Gets the text of the item.</summary>
    public string Title { get; }

    /// <summary>Gets the command line arguments as one text.</summary>
    public string Arguments { get; }

    /// <summary>Gets the full path of the program.</summary>
    public string ApplicationPath { get; }

    /// <summary>Gets the tooltip of the item.</summary>
    /// <exception cref="ArgumentException">The text contains a null character.</exception>
    public string Description
    {
        get;
        init
        {
            ShellPath.ThrowIfCut(value, nameof(value));
            field = value;
        }
    } = string.Empty;

    /// <summary>Gets the folder in which the program starts, or an empty string for the choice of Windows.</summary>
    /// <exception cref="ArgumentException">The text contains a null character.</exception>
    public string WorkingDirectory
    {
        get;
        init
        {
            ShellPath.ThrowIfCut(value, nameof(value));
            field = value;
        }
    } = string.Empty;

    /// <summary>Gets the file with the icon, or an empty string for the program.</summary>
    /// <exception cref="ArgumentException">The text contains a null character.</exception>
    public string IconPath
    {
        get;
        init
        {
            ShellPath.ThrowIfCut(value, nameof(value));
            field = value;
        }
    } = string.Empty;

    /// <summary>Gets the position of the icon in the file. A negative number is the resource identifier of the icon.</summary>
    public int IconIndex { get; init; }

    /// <summary>Gets a value indicating whether this is the separator.</summary>
    internal bool IsSeparator => ReferenceEquals(this, Separator);

    /// <summary>Gets the program of this process.</summary>
    /// <returns>The full path.</returns>
    private static string GetProcessPath()
    {
        using var process = Process.GetCurrentProcess();
        return process.GetProcessPath();
    }
}
