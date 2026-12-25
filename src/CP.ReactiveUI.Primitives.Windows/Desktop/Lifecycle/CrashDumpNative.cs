// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Lifecycle;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Lifecycle;
#endif

/// <summary>Calls the native function that writes a crash dump.</summary>
#if NETFRAMEWORK
internal static class CrashDumpNative
#else
internal static partial class CrashDumpNative
#endif
{
    /// <summary>Writes a dump.</summary>
    /// <param name="process">The process to read.</param>
    /// <param name="file">The open file to write to.</param>
    /// <param name="request">The dump.</param>
    /// <returns><see langword="true" /> on success. The last Windows error is an <c>HRESULT</c> otherwise.</returns>
    internal static unsafe bool Write(SafeProcessHandle process, SafeFileHandle file, CrashDumpRequest request)
    {
        // The exception is in the memory of this process, so ClientPointers stays zero.
        var exception = new MinidumpExceptionInformation { ThreadId = request.ThreadId, ExceptionPointers = unchecked((nuint)request.ExceptionAddress) };
        return NativeMethods.MiniDumpWriteDump(
            process,
            (uint)request.ProcessId,
            file,
            request.Flags,
            request.ExceptionAddress == 0 ? null : &exception,
            IntPtr.Zero,
            IntPtr.Zero);
    }

    /// <summary>Describes the exception for a dump (MINIDUMP_EXCEPTION_INFORMATION).</summary>
    [StructLayout(LayoutKind.Sequential, Pack = 4)]
    internal record struct MinidumpExceptionInformation
    {
        /// <summary>Gets or sets the thread with the exception.</summary>
        internal uint ThreadId { get; set; }

        /// <summary>Gets or sets the address of the native exception.</summary>
        internal UIntPtr ExceptionPointers { get; set; }

        /// <summary>Gets or sets a value that is not zero when the address belongs to the other process.</summary>
        internal int ClientPointers { get; set; }
    }

    /// <summary>The native functions.</summary>
#if NETFRAMEWORK
    private static class NativeMethods
#else
    private static partial class NativeMethods
#endif
    {
        /// <summary>Writes a dump of a process to a file.</summary>
        /// <param name="process">The process.</param>
        /// <param name="processId">The process identifier.</param>
        /// <param name="file">The file.</param>
        /// <param name="type">The content.</param>
        /// <param name="exception">The exception, or null.</param>
        /// <param name="userStream">The additional data, or zero.</param>
        /// <param name="callback">The callback, or zero.</param>
        /// <returns><see langword="true" /> on success.</returns>
#if NETFRAMEWORK
        [DllImport("dbghelp.dll", ExactSpelling = true, SetLastError = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static extern unsafe bool MiniDumpWriteDump(
            SafeProcessHandle process,
            uint processId,
            SafeFileHandle file,
            uint type,
            MinidumpExceptionInformation* exception,
            IntPtr userStream,
            IntPtr callback);
#else
        [LibraryImport("dbghelp.dll", SetLastError = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static unsafe partial bool MiniDumpWriteDump(
            SafeProcessHandle process,
            uint processId,
            SafeFileHandle file,
            uint type,
            MinidumpExceptionInformation* exception,
            IntPtr userStream,
            IntPtr callback);
#endif
    }
}
