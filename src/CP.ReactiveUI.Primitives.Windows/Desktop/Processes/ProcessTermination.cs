// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Processes;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Processes;
#endif

/// <summary>
/// Ends one process through its handle. The method of .NET throws when the process ends at the same moment, in a different way on each version.
/// </summary>
#if NETFRAMEWORK
internal static class ProcessTermination
#else
internal static partial class ProcessTermination
#endif
{
    /// <summary>The exit code of a process that this library ends.</summary>
    internal const int ExitCode = 1;

    /// <summary>Ends a process. A process that ended already stays as it is.</summary>
    /// <param name="process">The handle of a process that this application started.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static void End(SafeProcessHandle process) => _ = NativeMethods.TerminateProcess(process, ExitCode);

    /// <summary>The native function, which CsWin32 does not generate for this library.</summary>
#if NETFRAMEWORK
    private static class NativeMethods
#else
    private static partial class NativeMethods
#endif
    {
        /// <summary>Ends a process.</summary>
        /// <param name="process">The process.</param>
        /// <param name="exitCode">The exit code of the process.</param>
        /// <returns><see langword="true"/> when Windows ended the process.</returns>
#if NETFRAMEWORK
        [DllImport("kernel32.dll")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static extern bool TerminateProcess(SafeProcessHandle process, uint exitCode);
#else
        [LibraryImport("kernel32.dll")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static partial bool TerminateProcess(SafeProcessHandle process, uint exitCode);
#endif
    }
}
