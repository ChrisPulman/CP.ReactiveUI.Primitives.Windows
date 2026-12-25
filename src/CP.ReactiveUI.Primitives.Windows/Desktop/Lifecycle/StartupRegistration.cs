// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using Microsoft.Win32;
#if REACTIVE_SHIM
using CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Processes;
#else
using CP.ReactiveUI.Primitives.Windows.Desktop.Processes;
#endif

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Lifecycle;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Lifecycle;
#endif

/// <summary>Starts an application when the current user signs in, and reports whether the user allows it.</summary>
/// <remarks>
/// It uses the registry key <c>Software\Microsoft\Windows\CurrentVersion\Run</c> of the user that runs this process, so it needs no
/// administrator rights. A process that runs as another account, for example an elevated one, changes the entries of that account.
/// Windows ignores the entries in safe mode, and it does not start the programs in a fixed order. An application in an MSIX package has
/// its own copy of this key, which Windows does not use at sign-in. Such an application needs a startup task in its manifest.
/// </remarks>
[DebuggerDisplay("Startup of {Name}")]
public sealed class StartupRegistration
{
    /// <summary>The key with the command lines.</summary>
    private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";

    /// <summary>The key with the choice of the user. Microsoft does not document it, so the library only reads it.</summary>
    private const string ApprovedKey = @"Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run";

    /// <summary>The longest command line that Microsoft documents, in characters.</summary>
    private const int LongestCommandLine = 260;

    /// <summary>The bit in the first byte of the choice that turns an entry off.</summary>
    private const int DisabledFlag = 1;

    /// <summary>The length of the shortest root of a full path, for example <c>C:\</c>. The root of a path without a drive or a directory is shorter.</summary>
    private const int ShortestRoot = 3;

    /// <summary>The Windows error for a key that this process may not open.</summary>
    private const int AccessDenied = 5;

    /// <summary>The path of the key with the command lines.</summary>
    private readonly string _runKey;

    /// <summary>The path of the key with the choice of the user.</summary>
    private readonly string _approvedKey;

    /// <summary>Initializes a new instance of the <see cref="StartupRegistration" /> class.</summary>
    /// <param name="name">The name of the entry.</param>
    /// <param name="runKey">The path of the key with the command lines.</param>
    /// <param name="approvedKey">The path of the key with the choice of the user.</param>
    internal StartupRegistration(string name, string runKey, string approvedKey)
    {
        Name = name;
        _runKey = runKey;
        _approvedKey = approvedKey;
    }

    /// <summary>Gets the longest command line that Windows accepts for a start at sign-in, in characters.</summary>
    public static int MaxCommandLineLength => LongestCommandLine;

    /// <summary>Gets the name of the entry, which Task Manager shows when the program file has no description.</summary>
    public string Name { get; }

    /// <summary>Selects an entry of the current user. This does not change anything.</summary>
    /// <param name="name">The unique and stable name of the entry, for example "Contoso.Editor". It has no backslash.</param>
    /// <returns>The entry.</returns>
    /// <exception cref="ArgumentNullException">The name is <see langword="null" />.</exception>
    /// <exception cref="ArgumentException">The name is empty, only has white space, or has a backslash.</exception>
    public static StartupRegistration ForCurrentUser(string name)
    {
        Throw.IfNullOrWhiteSpace(name, nameof(name));
        return name.IndexOf('\\') < 0
            ? new(name, RunKey, ApprovedKey)
            : throw new ArgumentException("The name has a backslash.", nameof(name));
    }

    /// <summary>Gets the registered command line.</summary>
    /// <returns>The command line, or <see langword="null" /> when the application is not registered.</returns>
    /// <exception cref="NativeWin32Exception">The registry cannot be read.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public string? GetCommandLine() => Read(_runKey) as string;

    /// <summary>Gets the state of the entry.</summary>
    /// <returns>The state.</returns>
    /// <exception cref="NativeWin32Exception">The registry cannot be read.</exception>
    public StartupState GetState()
    {
        if (GetCommandLine() is null)
        {
            return StartupState.NotRegistered;
        }

        return Read(_approvedKey) is byte[] { Length: > 0 } choice && (choice[0] & DisabledFlag) != 0
            ? StartupState.DisabledByUser
            : StartupState.Enabled;
    }

    /// <summary>Registers a program or replaces its command line. A user who turned the entry off keeps it turned off.</summary>
    /// <param name="executablePath">The full path of the program.</param>
    /// <param name="arguments">The arguments, which are quoted when needed.</param>
    /// <exception cref="ArgumentNullException">The path or the list of arguments is <see langword="null" />.</exception>
    /// <exception cref="ArgumentException">
    /// The path is not a full path, an argument is <see langword="null" />, the path or an argument contains a null character, or the
    /// command line is longer than <see cref="MaxCommandLineLength" />.
    /// </exception>
    /// <exception cref="NativeWin32Exception">The registry cannot be changed.</exception>
    /// <remarks>
    /// Call it when the user changes the setting, not at each start. Microsoft advises that a program that Windows started from this key
    /// does not write to it, so nothing is written when the command line is the same.
    /// </remarks>
    public void Register(string executablePath, params string[] arguments)
    {
        Throw.IfNullOrWhiteSpace(executablePath, nameof(executablePath));
        ShellPath.ThrowIfCut(executablePath, nameof(executablePath));
        if (Path.GetPathRoot(executablePath)!.Length < ShortestRoot)
        {
            throw new ArgumentException("The path of the program is not a full path.", nameof(executablePath));
        }

        // Windows would start "C:\Program.exe" for a path with a space and without quotes.
        var commandLine = $"{CommandLineArguments.Join([executablePath], alwaysQuote: true)} {CommandLineArguments.Join(arguments)}".TrimEnd(' ');
        ShellPath.ThrowIfCut(commandLine, nameof(arguments));
        if (commandLine.Length > MaxCommandLineLength)
        {
            throw new ArgumentException("The command line is longer than 260 characters.", nameof(arguments));
        }

        if (commandLine.Equals(GetCommandLine(), StringComparison.Ordinal))
        {
            return;
        }

        _ = Access(() =>
        {
            using var key = Registry.CurrentUser.CreateSubKey(_runKey);
            key.SetValue(Name, commandLine, RegistryValueKind.String);
            return true;
        });
    }

    /// <summary>Removes the entry. Nothing happens when it does not exist.</summary>
    /// <exception cref="NativeWin32Exception">The registry cannot be changed.</exception>
    /// <remarks>Windows keeps the choice of a user who turned the entry off. A later registration is then still turned off.</remarks>
    public void Unregister() => _ = Access(() =>
    {
        using var key = Registry.CurrentUser.OpenSubKey(_runKey, writable: true);
        key?.DeleteValue(Name, throwOnMissingValue: false);
        return true;
    });

    /// <summary>Observes the state of the entry, starting with the current one.</summary>
    /// <returns>
    /// A stream that reports each different state and never completes. The current state arrives during the subscription, and the later
    /// ones arrive on a thread pool thread. It ends with a <see cref="NativeWin32Exception" /> when the registry cannot be read.
    /// </returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IObservable<StartupState> ObserveState() =>
        ReactiveSignal.Defer(() => CurrentUserKeys.ObserveValue(GetState, _runKey, FindExistingKey(_approvedKey)));

    /// <summary>Gets the Windows error of an exception of the registry.</summary>
    /// <param name="exception">The exception.</param>
    /// <returns>The error. The exception of .NET for a key that this process may not read has no Windows error, so the result is then 5 (ERROR_ACCESS_DENIED).</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static int GetErrorCode(Exception exception) => exception is System.Security.SecurityException ? AccessDenied : NativeError.ToErrorCode(exception.HResult);

    /// <summary>
    /// Finds the key itself or its nearest parent. Windows can only watch keys that exist, and the library must not create a key that
    /// Microsoft does not document. A change of the parent includes the creation of the key.
    /// </summary>
    /// <param name="path">The path of the key.</param>
    /// <returns>The path of the existing key.</returns>
    private static string FindExistingKey(string path)
    {
        while (!Exists(path))
        {
            path = path.Substring(0, path.LastIndexOf('\\'));
        }

        return path;
    }

    /// <summary>Checks whether a key of the current user exists.</summary>
    /// <param name="path">The path.</param>
    /// <returns><see langword="true" /> when it exists.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static bool Exists(string path) => Access(() =>
    {
        using var key = Registry.CurrentUser.OpenSubKey(path);
        return key is not null;
    });

    /// <summary>Runs a registry operation. .NET reports the errors of the registry with several exceptions.</summary>
    /// <typeparam name="T">The result type.</typeparam>
    /// <param name="operation">The operation.</param>
    /// <returns>The result of the operation.</returns>
    /// <exception cref="NativeWin32Exception">The operation failed.</exception>
    private static T Access<T>(Func<T> operation)
    {
        try
        {
            return operation();
        }
        catch (Exception exception)
        {
            throw new NativeWin32Exception(GetErrorCode(exception), exception.Message);
        }
    }

    /// <summary>Reads the entry in a key, without a change of environment variables in its text.</summary>
    /// <param name="path">The path of the key.</param>
    /// <returns>The value, or <see langword="null" /> when the key or the value does not exist.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private object? Read(string path) => Access(() =>
    {
        using var key = Registry.CurrentUser.OpenSubKey(path);
        return key?.GetValue(Name, null, RegistryValueOptions.DoNotExpandEnvironmentNames);
    });
}
