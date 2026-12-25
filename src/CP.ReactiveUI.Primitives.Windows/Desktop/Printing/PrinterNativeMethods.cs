// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Printing;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Printing;
#endif

/// <summary>Imports the print spooler functions. The functions can block for seconds, for example for an offline print server.</summary>
#if NETFRAMEWORK
internal static class PrinterNativeMethods
#else
internal static partial class PrinterNativeMethods
#endif
{
    /// <summary>Reports a failed native call.</summary>
    /// <param name="error">The Windows error, or zero.</param>
    /// <exception cref="NativeWin32Exception">The native call failed.</exception>
    internal static void Check(int error)
    {
        if (error != 0)
        {
            throw new NativeWin32Exception(error);
        }
    }

    /// <summary>Reports a failed native call with its Windows error.</summary>
    /// <param name="succeeded">Whether the native call succeeded.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static void Check(bool succeeded) => Check(ToError(succeeded));

    /// <summary>Gets the Windows error of a native call.</summary>
    /// <param name="succeeded">Whether the native call succeeded.</param>
    /// <returns>The Windows error, or zero.</returns>
    internal static int ToError(bool succeeded) => succeeded ? 0 : Marshal.GetLastWin32Error();

    /// <summary>Native Windows API declarations.</summary>
#if NETFRAMEWORK
    internal static class NativeMethods
#else
    internal static partial class NativeMethods
#endif
    {
        /// <summary>The library of the spooler functions.</summary>
        private const string Library = "winspool.drv";

        /// <summary>Lists printers.</summary>
        /// <param name="flags">The PRINTER_ENUM values.</param>
        /// <param name="name">The print server, or null.</param>
        /// <param name="level">The information level.</param>
        /// <param name="buffer">The buffer, or null.</param>
        /// <param name="size">The size of the buffer in bytes.</param>
        /// <param name="needed">Receives the needed size.</param>
        /// <param name="count">Receives the number of printers.</param>
        /// <returns>Whether the call succeeded.</returns>
#if NETFRAMEWORK
        [DllImport(Library, EntryPoint = "EnumPrintersW", CharSet = CharSet.Unicode, ExactSpelling = true, SetLastError = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static extern unsafe bool EnumPrinters(uint flags, string? name, uint level, byte* buffer, uint size, out uint needed, out uint count);
#else
        [LibraryImport(Library, EntryPoint = "EnumPrintersW", StringMarshalling = StringMarshalling.Utf16, SetLastError = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static unsafe partial bool EnumPrinters(uint flags, string? name, uint level, byte* buffer, uint size, out uint needed, out uint count);
#endif

        /// <summary>Opens a printer or a print server.</summary>
        /// <param name="name">The printer, or null for the local print server.</param>
        /// <param name="printer">Receives the handle. Only one thread at a time may use it.</param>
        /// <param name="defaults">The access rights, or zero for the rights to use it.</param>
        /// <returns>Whether the call succeeded.</returns>
#if NETFRAMEWORK
        [DllImport(Library, EntryPoint = "OpenPrinterW", CharSet = CharSet.Unicode, ExactSpelling = true, SetLastError = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static extern bool OpenPrinter(string? name, out PrinterHandle printer, nint defaults);
#else
        [LibraryImport(Library, EntryPoint = "OpenPrinterW", StringMarshalling = StringMarshalling.Utf16, SetLastError = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static partial bool OpenPrinter(string? name, out PrinterHandle printer, nint defaults);
#endif

        /// <summary>Closes a printer.</summary>
        /// <param name="printer">The handle.</param>
        /// <returns>Whether the call succeeded.</returns>
#if NETFRAMEWORK
        [DllImport(Library, ExactSpelling = true, SetLastError = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static extern bool ClosePrinter(nint printer);
#else
        [LibraryImport(Library, SetLastError = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static partial bool ClosePrinter(nint printer);
#endif

        /// <summary>Reads the state of a printer.</summary>
        /// <param name="printer">The printer.</param>
        /// <param name="level">The information level.</param>
        /// <param name="buffer">The buffer, or null.</param>
        /// <param name="size">The size of the buffer in bytes.</param>
        /// <param name="needed">Receives the needed size.</param>
        /// <returns>Whether the call succeeded.</returns>
#if NETFRAMEWORK
        [DllImport(Library, EntryPoint = "GetPrinterW", ExactSpelling = true, SetLastError = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static extern unsafe bool GetPrinter(PrinterHandle printer, uint level, byte* buffer, uint size, out uint needed);
#else
        [LibraryImport(Library, EntryPoint = "GetPrinterW", SetLastError = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static unsafe partial bool GetPrinter(PrinterHandle printer, uint level, byte* buffer, uint size, out uint needed);
#endif

        /// <summary>Lists the jobs of a printer.</summary>
        /// <param name="printer">The printer.</param>
        /// <param name="first">The position of the first job, starting with zero.</param>
        /// <param name="maximum">The largest number of jobs.</param>
        /// <param name="level">The information level.</param>
        /// <param name="buffer">The buffer, or null.</param>
        /// <param name="size">The size of the buffer in bytes.</param>
        /// <param name="needed">Receives the needed size.</param>
        /// <param name="count">Receives the number of jobs.</param>
        /// <returns>Whether the call succeeded.</returns>
#if NETFRAMEWORK
        [DllImport(Library, EntryPoint = "EnumJobsW", ExactSpelling = true, SetLastError = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static extern unsafe bool EnumJobs(PrinterHandle printer, uint first, uint maximum, uint level, byte* buffer, uint size, out uint needed, out uint count);
#else
        [LibraryImport(Library, EntryPoint = "EnumJobsW", SetLastError = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static unsafe partial bool EnumJobs(PrinterHandle printer, uint first, uint maximum, uint level, byte* buffer, uint size, out uint needed, out uint count);
#endif

        /// <summary>Changes a job.</summary>
        /// <param name="printer">The printer.</param>
        /// <param name="jobId">The job.</param>
        /// <param name="level">The information level, or zero without new values.</param>
        /// <param name="job">The new values, or zero.</param>
        /// <param name="command">The JOB_CONTROL value.</param>
        /// <returns>Whether the call succeeded.</returns>
#if NETFRAMEWORK
        [DllImport(Library, EntryPoint = "SetJobW", ExactSpelling = true, SetLastError = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static extern bool SetJob(PrinterHandle printer, uint jobId, uint level, nint job, uint command);
#else
        [LibraryImport(Library, EntryPoint = "SetJobW", SetLastError = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static partial bool SetJob(PrinterHandle printer, uint jobId, uint level, nint job, uint command);
#endif

        /// <summary>Gets the name of the default printer.</summary>
        /// <param name="buffer">The buffer, or null.</param>
        /// <param name="length">The length of the buffer in characters. It receives the length of the name.</param>
        /// <returns>Whether the call succeeded.</returns>
#if NETFRAMEWORK
        [DllImport(Library, EntryPoint = "GetDefaultPrinterW", ExactSpelling = true, SetLastError = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static extern unsafe bool GetDefaultPrinter(char* buffer, ref uint length);
#else
        [LibraryImport(Library, EntryPoint = "GetDefaultPrinterW", SetLastError = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static unsafe partial bool GetDefaultPrinter(char* buffer, ref uint length);
#endif

        /// <summary>Changes the default printer of the user.</summary>
        /// <param name="printerName">The printer name.</param>
        /// <returns>Whether the call succeeded.</returns>
#if NETFRAMEWORK
        [DllImport(Library, EntryPoint = "SetDefaultPrinterW", CharSet = CharSet.Unicode, ExactSpelling = true, SetLastError = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static extern bool SetDefaultPrinter(string printerName);
#else
        [LibraryImport(Library, EntryPoint = "SetDefaultPrinterW", StringMarshalling = StringMarshalling.Utf16, SetLastError = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static partial bool SetDefaultPrinter(string printerName);
#endif

        /// <summary>Creates a change notification.</summary>
        /// <param name="printer">The printer, which must stay open until the notification is closed.</param>
        /// <param name="filter">The PRINTER_CHANGE values.</param>
        /// <param name="options">The category of the printers, or zero.</param>
        /// <param name="notifyOptions">The fields to watch, or zero. It cannot be zero together with the filter.</param>
        /// <returns>The handle, which is signaled after a change. It is invalid after a failure.</returns>
#if NETFRAMEWORK
        [DllImport(Library, ExactSpelling = true, SetLastError = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static extern PrinterChangeHandle FindFirstPrinterChangeNotification(PrinterHandle printer, uint filter, uint options, nint notifyOptions);
#else
        [LibraryImport(Library, SetLastError = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static partial PrinterChangeHandle FindFirstPrinterChangeNotification(PrinterHandle printer, uint filter, uint options, nint notifyOptions);
#endif

        /// <summary>Resets a change notification. Windows allows this only after the notification was signaled.</summary>
        /// <param name="change">The notification.</param>
        /// <param name="changes">Receives the PRINTER_CHANGE values.</param>
        /// <param name="notifyOptions">The options, or zero.</param>
        /// <param name="information">The address that receives the new values, or zero.</param>
        /// <returns>Whether the call succeeded.</returns>
#if NETFRAMEWORK
        [DllImport(Library, ExactSpelling = true, SetLastError = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static extern bool FindNextPrinterChangeNotification(PrinterChangeHandle change, out uint changes, nint notifyOptions, nint information);
#else
        [LibraryImport(Library, SetLastError = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static partial bool FindNextPrinterChangeNotification(PrinterChangeHandle change, out uint changes, nint notifyOptions, nint information);
#endif

        /// <summary>Closes a change notification.</summary>
        /// <param name="change">The handle.</param>
        /// <returns>Whether the call succeeded.</returns>
#if NETFRAMEWORK
        [DllImport(Library, ExactSpelling = true, SetLastError = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static extern bool FindClosePrinterChangeNotification(nint change);
#else
        [LibraryImport(Library, SetLastError = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static partial bool FindClosePrinterChangeNotification(nint change);
#endif
    }
}
