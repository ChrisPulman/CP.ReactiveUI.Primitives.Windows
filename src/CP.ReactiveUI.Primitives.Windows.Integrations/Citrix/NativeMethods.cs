// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;

namespace CP.ReactiveUI.Primitives.Windows.Integrations.Citrix;

/// <summary>Citrix WFAPI native methods.</summary>
/// <remarks>
/// The functions are not declared as imports, because the name of the library depends on the process architecture and
/// its folder is only known from the PATH variable of the computer.
/// </remarks>
internal static class NativeMethods
{
    /// <summary>Coordinates the loading of the WFAPI module.</summary>
    private static readonly Lock NativeLibraryGate = new();

    /// <summary>Loads native modules and exports.</summary>
    private static INativeLibrary _nativeLibrary = NativeLibraryAdapter.Instance;

    /// <summary>The cached WFAPI module handle.</summary>
    private static IntPtr _citrixApiModule;

    /// <summary>The cached WFQuerySessionInformationW function.</summary>
    private static QuerySessionInformationDelegate _querySessionInformation;

    /// <summary>The cached WFWaitSystemEvent function.</summary>
    private static WaitSystemEventDelegate _waitSystemEvent;

    /// <summary>The cached WFFreeMemory function.</summary>
    private static FreeMemoryDelegate _freeMemory;

    /// <summary>Loads native modules and retrieves their exports.</summary>
    internal interface INativeLibrary
    {
        /// <summary>Loads a native module.</summary>
        /// <param name="libraryName">The file name of the native library.</param>
        /// <returns>The native module handle.</returns>
        IntPtr Load(string libraryName);

        /// <summary>Gets an export from a native module.</summary>
        /// <param name="module">The native module handle.</param>
        /// <param name="exportName">The export name.</param>
        /// <returns>The native export pointer.</returns>
        IntPtr GetExport(IntPtr module, string exportName);
    }

    /// <summary>Queries session information from the Citrix WFAPI.</summary>
    /// <param name="serverHandle">The server handle, or zero for the current server.</param>
    /// <param name="sessionId">The session ID, or -1 for the current session.</param>
    /// <param name="infoType">The information type to retrieve.</param>
    /// <param name="buffer">The returned buffer pointer.</param>
    /// <param name="bytesReturned">The number of bytes returned.</param>
    /// <returns><see langword="true"/> when the query succeeds.</returns>
    internal static bool WFQuerySessionInformation(
        IntPtr serverHandle,
        int sessionId,
        InfoClasses infoType,
        out IntPtr buffer,
        out int bytesReturned)
    {
        _querySessionInformation ??= Marshal.GetDelegateForFunctionPointer<QuerySessionInformationDelegate>(GetExport("WFQuerySessionInformationW"));
        return _querySessionInformation(serverHandle, sessionId, infoType, out buffer, out bytesReturned);
    }

    /// <summary>Waits for a Citrix session event.</summary>
    /// <param name="serverHandle">The server handle, or zero for the current server.</param>
    /// <param name="eventMask">The event mask.</param>
    /// <param name="eventFlags">The event flags that occurred.</param>
    /// <returns><see langword="true"/> when an event is returned.</returns>
    internal static bool WFWaitSystemEvent(IntPtr serverHandle, EventMask eventMask, out EventMask eventFlags)
    {
        _waitSystemEvent ??= Marshal.GetDelegateForFunctionPointer<WaitSystemEventDelegate>(GetExport(nameof(WFWaitSystemEvent)));
        return _waitSystemEvent(serverHandle, eventMask, out eventFlags);
    }

    /// <summary>Frees memory allocated by WFQuerySessionInformation.</summary>
    /// <param name="memory">The memory pointer to free.</param>
    internal static void WFFreeMemory(IntPtr memory)
    {
        _freeMemory ??= Marshal.GetDelegateForFunctionPointer<FreeMemoryDelegate>(GetExport(nameof(WFFreeMemory)));
        _freeMemory(memory);
    }

    /// <summary>Gets the file name of the WFAPI library for a process architecture.</summary>
    /// <param name="is64BitProcess">Whether the process has 64 bits.</param>
    /// <returns>The file name.</returns>
    internal static string GetLibraryName(bool is64BitProcess) => is64BitProcess ? "WFAPI64.dll" : "WFAPI.dll";

    /// <summary>Finds a library in the system directory and in the folders of a PATH variable.</summary>
    /// <param name="libraryName">The file name of the library.</param>
    /// <param name="systemDirectory">The system directory, which is searched first.</param>
    /// <param name="searchPath">The folders of the variable, separated by semicolons, or <see langword="null" /> when it does not exist.</param>
    /// <returns>The full path of the library, or <see langword="null" /> when no folder has it.</returns>
    internal static string FindLibrary(string libraryName, string systemDirectory, string searchPath)
    {
        foreach (var entry in $"{systemDirectory};{searchPath}".Split(';'))
        {
            var folder = entry.Trim(' ', '"');

            // Only a folder with a drive is safe: any other one depends on the current directory or on another computer.
            if (folder.IndexOf(@":\", StringComparison.Ordinal) == 1 && File.Exists($@"{folder}\{libraryName}"))
            {
                return Path.GetFullPath($@"{folder}\{libraryName}");
            }
        }

        return null;
    }

    /// <summary>Replaces the native-library adapter and clears cached WFAPI handles.</summary>
    /// <param name="nativeLibrary">The replacement native-library adapter.</param>
    /// <returns>The replaced native-library adapter.</returns>
    internal static INativeLibrary ExchangeNativeLibrary(INativeLibrary nativeLibrary)
    {
        Throw.IfNull(nativeLibrary);
        lock (NativeLibraryGate)
        {
            var previousNativeLibrary = _nativeLibrary;
            _nativeLibrary = nativeLibrary;
            _citrixApiModule = IntPtr.Zero;
            _querySessionInformation = null;
            _waitSystemEvent = null;
            _freeMemory = null;
            return previousNativeLibrary;
        }
    }

    /// <summary>Gets a WFAPI function and loads WFAPI when it is not loaded.</summary>
    /// <param name="exportName">The export name.</param>
    /// <returns>The export pointer.</returns>
    private static IntPtr GetExport(string exportName)
    {
        lock (NativeLibraryGate)
        {
            if (_citrixApiModule == IntPtr.Zero)
            {
                _citrixApiModule = _nativeLibrary.Load(GetLibraryName(Environment.Is64BitProcess));
            }

            return _nativeLibrary.GetExport(_citrixApiModule, exportName);
        }
    }

    /// <summary>Loads modules from the folders that only an administrator can change.</summary>
    internal sealed class NativeLibraryAdapter : INativeLibrary
    {
        /// <summary>The shared native-library adapter instance.</summary>
        internal static readonly INativeLibrary Instance = new NativeLibraryAdapter();

        /// <summary>Initializes a new instance of the <see cref="NativeLibraryAdapter"/> class.</summary>
        private NativeLibraryAdapter()
        {
        }

        /// <inheritdoc />
        /// <exception cref="DllNotFoundException">The library does not exist or cannot be loaded.</exception>
        /// <remarks>
        /// Citrix installs WFAPI in its own folder and adds the folder to the PATH variable of the computer.
        /// The variable of the process is not used, because every user can change it.
        /// </remarks>
        public IntPtr Load(string libraryName)
        {
            var path = FindLibrary(libraryName, Environment.SystemDirectory, Environment.GetEnvironmentVariable("PATH", EnvironmentVariableTarget.Machine))
                ?? throw new DllNotFoundException($"'{libraryName}' is not in the system directory and not in a folder of the PATH variable of the computer.");
            return NativeLibrary.Load(path, typeof(NativeMethods).Assembly, DllImportSearchPath.UseDllDirectoryForDependencies | DllImportSearchPath.System32);
        }

        /// <inheritdoc />
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IntPtr GetExport(IntPtr module, string exportName) => NativeLibrary.GetExport(module, exportName);
    }
}
