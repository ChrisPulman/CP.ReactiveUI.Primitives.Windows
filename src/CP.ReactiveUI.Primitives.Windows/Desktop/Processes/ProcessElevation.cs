// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using CP.ReactiveUI.Primitives.Windows.Native.Security;
using CP.ReactiveUI.Primitives.Windows.Native.Security.Enums;

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Processes;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Processes;
#endif

/// <summary>Reports whether processes have the rights of an administrator, and starts this program again with them.</summary>
/// <remarks>The methods work on every thread, and need no window and no message loop.</remarks>
public static class ProcessElevation
{
    /// <summary>The right to read a token.</summary>
    private const uint TokenQuery = 0x0008;

    /// <summary>Gets a value indicating whether this process has the rights of an administrator.</summary>
    /// <remarks>The value is also <see langword="true"/> for the system account and for an administrator without User Account Control.</remarks>
    public static bool IsElevated => Capture().IsElevated;

    /// <summary>Gets the rights of this process.</summary>
    /// <returns>The rights.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ProcessElevationState Capture() => Capture(Kernel32Api.GetCurrentProcessId());

    /// <summary>Gets the rights of a process.</summary>
    /// <param name="processId">The process identifier.</param>
    /// <returns>The rights.</returns>
    /// <exception cref="Win32Exception">
    /// The process does not exist (error 87), or this process may not read its rights (error 5). A process without the rights of an administrator
    /// cannot read those of a service or of another user.
    /// </exception>
    public static ProcessElevationState Capture(int processId)
    {
        using var process = ProcessQueryHandle.Open(processId);
        return Read(process);
    }

    /// <summary>Starts this program again with the rights of an administrator. This process goes on, so end it when the method returns <see langword="true"/>.</summary>
    /// <param name="arguments">The arguments. Each value arrives as one argument, also with spaces and quotation marks.</param>
    /// <returns><see langword="true"/> when the program started; <see langword="false"/> when the user refused.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="arguments"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">An argument is <see langword="null"/> or contains a null character.</exception>
    /// <exception cref="Win32Exception">The program cannot start, or the path of this program cannot be read.</exception>
    /// <remarks>
    /// <para>
    /// The method waits until the user answers the question of Windows. Windows shows the question at once only while this program is in the
    /// foreground; otherwise it blinks in the taskbar. A process that has the rights already starts the program without a question.
    /// </para>
    /// <para>
    /// The application needs its own executable file: a program that runs as <c>dotnet app.dll</c> would start <c>dotnet.exe</c>. Dispose a
    /// <c>SingleInstance</c> before the call, or the new process hands its arguments to this one. The new process can have another
    /// working directory, so pass full paths.
    /// </para>
    /// </remarks>
    public static bool TryRestart(params string[] arguments)
    {
        using var process = Process.GetCurrentProcess();
        var result = ShellLauncher.RunAsAdministrator(process.MainModule!.FileName, arguments);
        if (!result.IsSuccess && result.Status != ShellLaunchStatus.Cancelled)
        {
            throw new Win32Exception(result.ErrorCode);
        }

        return result.IsSuccess;
    }

    /// <summary>Reads the rights of a process from its token.</summary>
    /// <param name="process">The process, which needs the right to query it.</param>
    /// <returns>The rights.</returns>
    /// <exception cref="Win32Exception">Windows cannot open or read the token.</exception>
    internal static ProcessElevationState Read(SafeProcessHandle process)
    {
        if (ProcessNative.NativeMethods.OpenProcessToken(process, TokenQuery, out var token) == 0)
        {
            throw new Win32Exception(Marshal.GetLastWin32Error());
        }

        try
        {
            return new(
                Advapi32Api.GetTokenInteger(token, TokenInformationClasses.TokenElevation) != 0,
                (ProcessElevationKind)Advapi32Api.GetTokenInteger(token, TokenInformationClasses.TokenElevationType),
                RoundDown(Advapi32Api.GetTokenIntegrityLevel(token)));
        }
        finally
        {
            _ = ProcessNative.NativeMethods.CloseHandle(token);
        }
    }

    /// <summary>Finds the highest named level that is not above a level.</summary>
    /// <param name="level">The level.</param>
    /// <returns>The named level.</returns>
    private static ProcessIntegrityLevel RoundDown(int level) => level switch
    {
        >= (int)ProcessIntegrityLevel.Protected => ProcessIntegrityLevel.Protected,
        >= (int)ProcessIntegrityLevel.System => ProcessIntegrityLevel.System,
        >= (int)ProcessIntegrityLevel.High => ProcessIntegrityLevel.High,
        >= (int)ProcessIntegrityLevel.MediumPlus => ProcessIntegrityLevel.MediumPlus,
        >= (int)ProcessIntegrityLevel.Medium => ProcessIntegrityLevel.Medium,
        >= (int)ProcessIntegrityLevel.Low => ProcessIntegrityLevel.Low,
        _ => ProcessIntegrityLevel.Untrusted,
    };
}
