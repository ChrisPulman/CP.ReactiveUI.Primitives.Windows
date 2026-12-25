// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Processes;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Processes;
#endif

/// <summary>Builds a launch with an action, arguments and a window state.</summary>
/// <remarks>
/// <para>
/// Windows opens the target like a double-click does. So a program or script runs, and an address starts the application that is registered
/// for it. Do not pass a target from data that you do not trust. <see cref="ShellLauncher.Open"/> and <see cref="ShellLauncher.OpenWebPage"/>
/// limit what a target can be.
/// </para>
/// <para>
/// The started application has the rights of this process, also when this process is elevated. In a service it runs in session 0, where no
/// user sees it.
/// </para>
/// </remarks>
/// <example><c>ShellLaunchResult printed = new ShellLaunchBuilder(@"C:\Reports\June.pdf").WithVerb("print").Start();</c></example>
[DebuggerDisplay("{_target}, action: {_verb}")]
public sealed class ShellLaunchBuilder
{
    /// <summary>The file, folder, program or address.</summary>
    private readonly string _target;

    /// <summary>The action, or null for the default one.</summary>
    private string? _verb;

    /// <summary>The command line arguments.</summary>
    private string _arguments = string.Empty;

    /// <summary>The working folder, or null for the current one.</summary>
    private string? _workingDirectory;

    /// <summary>The requested state of the window.</summary>
    private ShowWindowCommands _windowState = ShowWindowCommands.Normal;

    /// <summary>The window that owns the dialogs, or zero.</summary>
    private IntPtr _ownerHandle;

    /// <summary>Whether Windows shows its own error messages.</summary>
    private bool _showsErrors;

    /// <summary>Initializes a new instance of the <see cref="ShellLaunchBuilder"/> class.</summary>
    /// <param name="target">
    /// The file, folder, program or address. A full path is normalized, and any other text is passed to Windows unchanged. Windows looks for
    /// a program without a path in the current directory and in the search path, so pass a full path when you can. Windows also looks for a
    /// program when the name has no extension: the path of a folder <c>Setup</c> starts a <c>Setup.exe</c> next to it. End the path of a
    /// folder with a backslash, or use <see cref="ShellLauncher.Open"/>.
    /// </param>
    /// <exception cref="ArgumentNullException"><paramref name="target"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="target"/> is empty, has only white space, or contains a null character.</exception>
    /// <exception cref="PathTooLongException"><paramref name="target"/> is a path that is longer than Windows allows.</exception>
    public ShellLaunchBuilder(string target)
    {
        Throw.IfNullOrWhiteSpace(target, nameof(target));
        ShellPath.ThrowIfCut(target, nameof(target));
        _target = ShellPath.IsRooted(target) ? ShellPath.GetFullPath(target) : target;
    }

    /// <summary>Selects the action.</summary>
    /// <param name="verb">
    /// An action that the target supports, such as <c>edit</c>, <c>print</c>, <c>openas</c>, <c>runas</c> or <c>properties</c>.
    /// <see langword="null"/> uses the default action of the target. The window of <c>properties</c> belongs to this process: start it on a
    /// user interface thread that keeps running.
    /// </param>
    /// <returns>This builder.</returns>
    /// <exception cref="ArgumentException"><paramref name="verb"/> contains a null character.</exception>
    public ShellLaunchBuilder WithVerb(string? verb)
    {
        ShellPath.ThrowIfCut(verb, nameof(verb));
        _verb = verb;
        return this;
    }

    /// <summary>Sets the arguments of a program. Each value arrives as one argument, also with spaces and quotation marks.</summary>
    /// <param name="arguments">
    /// The arguments. The command processor <c>cmd.exe</c> and batch files split a command line by other rules, so do not pass text that you
    /// do not trust to them.
    /// </param>
    /// <returns>This builder.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="arguments"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">An argument is <see langword="null"/> or contains a null character.</exception>
    public ShellLaunchBuilder WithArguments(params string[] arguments)
    {
        var line = CommandLineArguments.Join(arguments);
        ShellPath.ThrowIfCut(line, nameof(arguments));
        _arguments = line;
        return this;
    }

    /// <summary>Sets the working folder of the application.</summary>
    /// <param name="directory">The full path, or <see langword="null"/> for the current directory of this process.</param>
    /// <returns>This builder.</returns>
    /// <exception cref="ArgumentException"><paramref name="directory"/> contains a null character.</exception>
    public ShellLaunchBuilder WithWorkingDirectory(string? directory)
    {
        ShellPath.ThrowIfCut(directory, nameof(directory));
        _workingDirectory = directory;
        return this;
    }

    /// <summary>Selects how the application shows its window. Many applications ignore it.</summary>
    /// <param name="windowState">The state of the window.</param>
    /// <returns>This builder.</returns>
    public ShellLaunchBuilder WithWindowState(ShowWindowCommands windowState)
    {
        _windowState = windowState;
        return this;
    }

    /// <summary>Sets the window that owns the dialogs of Windows.</summary>
    /// <param name="ownerHandle">The handle of the window, or <see cref="IntPtr.Zero"/> for no owner.</param>
    /// <returns>This builder.</returns>
    public ShellLaunchBuilder WithOwner(IntPtr ownerHandle)
    {
        _ownerHandle = ownerHandle;
        return this;
    }

    /// <summary>Lets Windows show its own error messages. The result is the same. Security prompts appear in any case.</summary>
    /// <returns>This builder.</returns>
    public ShellLaunchBuilder WithErrorDialogs()
    {
        _showsErrors = true;
        return this;
    }

    /// <summary>Launches the target and waits until Windows has started it. The call can take seconds, and as long as a prompt is open.</summary>
    /// <returns>The outcome, also when Windows could not open the target.</returns>
    /// <exception cref="Win32Exception">COM cannot be initialized.</exception>
    /// <remarks>The call works on every thread. Windows needs a single-threaded apartment for it, so another thread waits for a new one.</remarks>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ShellLaunchResult Start() => Start(ShellLauncher.Api);

    /// <summary>Launches the target with the supplied native functions.</summary>
    /// <param name="api">The native functions.</param>
    /// <returns>The outcome.</returns>
    internal ShellLaunchResult Start(IShellLaunchApi api)
    {
        ShellLaunchRequest request = new(_target, _verb, _arguments, _workingDirectory, _windowState, _ownerHandle.ToInt64(), _showsErrors);
        return new(ComApartment.Run(ApartmentState.STA, () => api.Execute(request)));
    }
}
