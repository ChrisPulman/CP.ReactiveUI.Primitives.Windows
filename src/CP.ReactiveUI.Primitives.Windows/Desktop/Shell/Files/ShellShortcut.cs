// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
using CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Processes;

namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files;
#else
using CP.ReactiveUI.Primitives.Windows.Desktop.Processes;

namespace CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files;
#endif

/// <summary>Describes a shortcut file (<c>.lnk</c>). An instance never changes: each With method returns a changed copy.</summary>
/// <remarks>
/// The class works on every thread, in a service and without Explorer. It never looks for a moved target and shows no window. Folders of all
/// users need administrator rights.
/// </remarks>
/// <example><c>new ShellShortcut(@"C:\Program Files\Contoso\Sync.exe").WithArguments("--background").Save(@"C:\Links\Sync.lnk");</c></example>
[DebuggerDisplay("{TargetPath} {Arguments}")]
public sealed class ShellShortcut
{
    /// <summary>The extension of shortcut files.</summary>
    private const string Extension = ".lnk";

    /// <summary>The values.</summary>
    private readonly ShellShortcutData _data;

    /// <summary>Initializes a new instance of the <see cref="ShellShortcut"/> class for a file, folder or program.</summary>
    /// <param name="targetPath">
    /// The full path, which Windows limits to 259 characters. It can start with an environment variable, for example
    /// <c>%SystemRoot%\notepad.exe</c>. The target does not have to exist. Versions before Windows 10 version 1703 replace the spaces in the
    /// path when its drive does not exist.
    /// </param>
    /// <exception cref="ArgumentNullException"><paramref name="targetPath"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="targetPath"/> is no full path, or contains a null character.</exception>
    public ShellShortcut(string targetPath)
        : this(new ShellShortcutData { TargetPath = GetTarget(targetPath) })
    {
    }

    /// <summary>Initializes a new instance of the <see cref="ShellShortcut"/> class with all values.</summary>
    /// <param name="data">The values.</param>
    private ShellShortcut(ShellShortcutData data) => _data = data;

    /// <summary>Gets the target. It is empty when the target is not a file or folder.</summary>
    /// <remarks>
    /// Environment variables are not expanded. Windows can replace the start of a path with an environment variable when it writes the file, so
    /// use <see cref="Environment.ExpandEnvironmentVariables"/> before you compare or open a loaded path.
    /// </remarks>
    public string TargetPath => _data.TargetPath;

    /// <summary>Gets the command-line arguments.</summary>
    public string Arguments => _data.Arguments;

    /// <summary>Gets the working folder.</summary>
    public string WorkingDirectory => _data.WorkingDirectory;

    /// <summary>Gets the description, which Explorer shows as a tooltip.</summary>
    public string Description => _data.Description;

    /// <summary>Gets the file that contains the icon. An empty text means the icon of the target.</summary>
    /// <remarks>The path can contain environment variables, as in <see cref="TargetPath"/>.</remarks>
    public string IconPath => _data.IconPath;

    /// <summary>Gets the index of the icon in its file. A negative number is the resource identifier of the icon.</summary>
    public int IconIndex => _data.IconIndex;

    /// <summary>Gets how the window of the program is shown.</summary>
    public ShowWindowCommands WindowState => _data.WindowState;

    /// <summary>Gets the Application User Model ID, which connects the shortcut with windows, jump lists and notifications. It is empty without one.</summary>
    public string ApplicationUserModelId => _data.ApplicationUserModelId;

    /// <summary>Gets a value indicating whether the program starts with administrator rights.</summary>
    public bool RunsAsAdministrator => _data.RunsAsAdministrator;

    /// <summary>Reads a shortcut file. The target does not have to exist.</summary>
    /// <param name="shortcutPath">The path of the file, which ends with <c>.lnk</c>.</param>
    /// <returns>The shortcut.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="shortcutPath"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="shortcutPath"/> does not end with <c>.lnk</c>, or contains a null character.</exception>
    /// <exception cref="Win32Exception">The file does not exist, cannot be read, or is no shortcut.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ShellShortcut Load(string shortcutPath) => new(ShellShortcutStore.Windows.Load(GetShortcutPath(shortcutPath)));

    /// <summary>Sets the target.</summary>
    /// <param name="targetPath">The full path, which can start with an environment variable, as in the constructor.</param>
    /// <returns>A changed copy.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="targetPath"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="targetPath"/> is no full path, or contains a null character.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ShellShortcut WithTarget(string targetPath) => new(_data with { TargetPath = GetTarget(targetPath) });

    /// <summary>Sets the command-line arguments. Put a value with spaces between quotation marks.</summary>
    /// <param name="arguments">The arguments, or an empty text.</param>
    /// <returns>A changed copy.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="arguments"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="arguments"/> contains a null character.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ShellShortcut WithArguments(string arguments) => new(_data with { Arguments = GetText(arguments, nameof(arguments)) });

    /// <summary>Sets the working folder.</summary>
    /// <param name="directory">The full path, which can contain environment variables, or an empty text.</param>
    /// <returns>A changed copy.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="directory"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="directory"/> contains a null character.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ShellShortcut WithWorkingDirectory(string directory) => new(_data with { WorkingDirectory = GetText(directory, nameof(directory)) });

    /// <summary>Sets the description.</summary>
    /// <param name="description">The description, or an empty text. Windows returns at most 1,024 characters of it.</param>
    /// <returns>A changed copy.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="description"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="description"/> contains a null character.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ShellShortcut WithDescription(string description) => new(_data with { Description = GetText(description, nameof(description)) });

    /// <summary>Sets the icon.</summary>
    /// <param name="path">
    /// The full path of a program, library or <c>.ico</c> file, which can contain environment variables. An empty text means the icon of the
    /// target.
    /// </param>
    /// <param name="index">The index of the icon in its file, which starts at 0. A negative number is the resource identifier of the icon.</param>
    /// <returns>A changed copy.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="path"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="path"/> contains a null character.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ShellShortcut WithIcon(string path, int index) => new(_data with { IconPath = GetText(path, nameof(path)), IconIndex = index });

    /// <summary>Sets how the window of the program is shown.</summary>
    /// <param name="windowState">
    /// <see cref="ShowWindowCommands.Normal"/>, <see cref="ShowWindowCommands.Maximize"/> or <see cref="ShowWindowCommands.ShowMinNoActivation"/>.
    /// A shortcut file supports no other value.
    /// </param>
    /// <returns>A changed copy.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="windowState"/> is another value.</exception>
    public ShellShortcut WithWindowState(ShowWindowCommands windowState) =>
        windowState is ShowWindowCommands.Normal or ShowWindowCommands.Maximize or ShowWindowCommands.ShowMinNoActivation
            ? new(_data with { WindowState = windowState })
            : throw new ArgumentOutOfRangeException(nameof(windowState), windowState, "A shortcut supports only Normal, Maximize and ShowMinNoActivation.");

    /// <summary>
    /// Sets the Application User Model ID, which connects the shortcut with the windows and the jump list of the application. An application
    /// without a package also needs a shortcut with this ID in the Start menu for toast notifications, unless it uses the Windows App SDK. The
    /// balloons of <c>NotificationIcon</c> do not need it.
    /// </summary>
    /// <param name="applicationUserModelId">The ID, for example <c>Contoso.Sync</c>.</param>
    /// <returns>A changed copy.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="applicationUserModelId"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">
    /// <paramref name="applicationUserModelId"/> is empty, has white space, or is longer than 128 characters.
    /// </exception>
    public ShellShortcut WithApplicationUserModelId(string applicationUserModelId)
    {
        AppUserModelIdRule.Validate(applicationUserModelId, nameof(applicationUserModelId));
        return new(_data with { ApplicationUserModelId = GetText(applicationUserModelId, nameof(applicationUserModelId)) });
    }

    /// <summary>Starts the program with administrator rights. Windows then asks the user at each start.</summary>
    /// <param name="isRequired">Whether the program needs administrator rights.</param>
    /// <returns>A changed copy.</returns>
    /// <remarks>Use this for a program of another vendor. Your own application asks for the rights in its application manifest.</remarks>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ShellShortcut WithRunAsAdministrator(bool isRequired) => new(_data with { RunsAsAdministrator = isRequired });

    /// <summary>
    /// Writes the shortcut file. When the file exists, it gets all values of this instance, and values that this class does not know stay, for
    /// example a keyboard shortcut.
    /// </summary>
    /// <param name="shortcutPath">The path of the file, which ends with <c>.lnk</c>. Its folder must exist.</param>
    /// <exception cref="ArgumentNullException"><paramref name="shortcutPath"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="shortcutPath"/> does not end with <c>.lnk</c>, or contains a null character.</exception>
    /// <exception cref="Win32Exception">The file cannot be written, or an existing file is no shortcut.</exception>
    /// <exception cref="InvalidOperationException">
    /// <see cref="TargetPath"/> is empty, and the file does not exist or has a target. A shortcut to an item that is not a file can only be
    /// written to its own file.
    /// </exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Save(string shortcutPath) => ShellShortcutStore.Windows.Save(GetShortcutPath(shortcutPath), _data);

    /// <summary>Checks and completes the path of a shortcut file.</summary>
    /// <param name="shortcutPath">The path.</param>
    /// <returns>The full path.</returns>
    /// <exception cref="ArgumentException">The path has another extension.</exception>
    private static string GetShortcutPath(string shortcutPath)
    {
        Throw.IfNullOrWhiteSpace(shortcutPath, nameof(shortcutPath));
        ShellPath.ThrowIfCut(shortcutPath, nameof(shortcutPath));
        return shortcutPath.EndsWith(Extension, StringComparison.OrdinalIgnoreCase)
            ? ShellPath.GetFullPath(shortcutPath)
            : throw new ArgumentException("The path of a shortcut file ends with .lnk.", nameof(shortcutPath));
    }

    /// <summary>Checks the target.</summary>
    /// <param name="targetPath">The target.</param>
    /// <returns>The full path, or the unchanged text when it starts with an environment variable.</returns>
    /// <exception cref="ArgumentException">The target is no full path.</exception>
    private static string GetTarget(string targetPath)
    {
        Throw.IfNullOrWhiteSpace(targetPath, nameof(targetPath));
        ShellPath.ThrowIfCut(targetPath, nameof(targetPath));
        if (ShellPath.IsFullPath(targetPath))
        {
            return ShellPath.GetFullPath(targetPath);
        }

        return targetPath[0] == '%'
            ? targetPath
            : throw new ArgumentException("The target is a full path, or a path that starts with an environment variable.", nameof(targetPath));
    }

    /// <summary>Checks a text.</summary>
    /// <param name="text">The text.</param>
    /// <param name="parameterName">The name of the parameter.</param>
    /// <returns>The same text.</returns>
    private static string GetText(string text, string parameterName)
    {
        Throw.IfNull(text, parameterName);
        ShellPath.ThrowIfCut(text, parameterName);
        return text;
    }
}
