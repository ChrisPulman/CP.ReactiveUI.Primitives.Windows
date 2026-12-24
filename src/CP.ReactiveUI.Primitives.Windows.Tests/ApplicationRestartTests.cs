// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Verifies the restart registration that Windows keeps for this process.</summary>
#if NETFRAMEWORK
public sealed class ApplicationRestartTests
#else
public sealed partial class ApplicationRestartTests
#endif
{
    /// <summary>The registered command line.</summary>
    private const string CommandLine = "--resume \"last document\"";

    /// <summary>Verifies that Windows holds the command line and the flags until the registration is removed.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Registration_IsKnownToWindowsUntilItIsRemovedAsync()
    {
        const ApplicationRestartFlags flags = ApplicationRestartFlags.RestartNoCrash | ApplicationRestartFlags.RestartNoReboot;
        (int Result, string CommandLine, uint Flags) registered;
        ApplicationRestartManager.RegisterForRestart(CommandLine, flags);
        try
        {
            registered = ReadRegistration();
        }
        finally
        {
            ApplicationRestartManager.UnregisterForRestart();
        }

        var removed = ReadRegistration();

        await Assert.That(registered.Result).IsEqualTo(0);
        await Assert.That(registered.CommandLine).IsEqualTo(CommandLine);
        await Assert.That(registered.Flags).IsEqualTo((uint)flags);
        await Assert.That(removed.Result).IsNotEqualTo(0);
    }

    /// <summary>Reads the restart registration of this process.</summary>
    /// <returns>The HRESULT, and the command line and flags when the process is registered.</returns>
    private static unsafe (int Result, string CommandLine, uint Flags) ReadRegistration()
    {
        var buffer = new char[ApplicationRestartManager.MaxCommandLineLength + 1];
        var size = (uint)buffer.Length;
        using var process = Process.GetCurrentProcess();
        fixed (char* commandLine = buffer)
        {
            var result = NativeMethods.GetApplicationRestartSettings(process.Handle, commandLine, ref size, out var flags);
            return (result, new(commandLine), flags);
        }
    }

    /// <summary>Contains the native entry point that reads a restart registration.</summary>
#if NETFRAMEWORK
    private static class NativeMethods
#else
    private static partial class NativeMethods
#endif
    {
        /// <summary>Gets the restart registration of a process.</summary>
        /// <param name="processHandle">The process handle.</param>
        /// <param name="commandLine">The buffer for the command line.</param>
        /// <param name="size">The size of the buffer in characters.</param>
        /// <param name="flags">The restart flags.</param>
        /// <returns>The HRESULT.</returns>
#if NETFRAMEWORK
        [DllImport("kernel32")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static extern unsafe int GetApplicationRestartSettings(IntPtr processHandle, char* commandLine, ref uint size, out uint flags);
#else
        [LibraryImport("kernel32")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static unsafe partial int GetApplicationRestartSettings(IntPtr processHandle, char* commandLine, ref uint size, out uint flags);
#endif
    }
}
