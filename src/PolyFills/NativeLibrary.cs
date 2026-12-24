// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#if NETFRAMEWORK
namespace System.Runtime.InteropServices;

/// <summary>Compatibility implementation of the modern NativeLibrary API for .NET Framework.</summary>
internal static class NativeLibrary
{
    /// <summary>Loads a native library.</summary>
    /// <param name="libraryPath">The library path or name.</param>
    /// <returns>The loaded module handle.</returns>
    /// <exception cref="DllNotFoundException">The native library could not be loaded.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static IntPtr Load(string libraryPath) => LoadWithSearchPath(libraryPath, default);

    /// <summary>Loads a native library.</summary>
    /// <param name="libraryName">The library name.</param>
    /// <param name="assembly">The assembly requesting the load, whose directory is not searched.</param>
    /// <param name="searchPath">The directories to search, or null for the default search of Windows.</param>
    /// <returns>The loaded module handle.</returns>
    /// <exception cref="DllNotFoundException">The native library could not be loaded.</exception>
    internal static IntPtr Load(string libraryName, ReflectionAssembly assembly, DllImportSearchPath? searchPath)
    {
        _ = assembly;
        return LoadWithSearchPath(libraryName, searchPath.GetValueOrDefault() & ~DllImportSearchPath.AssemblyDirectory);
    }

    /// <summary>Gets an exported symbol address.</summary>
    /// <param name="handle">The module handle.</param>
    /// <param name="name">The export name.</param>
    /// <returns>The export address.</returns>
    /// <exception cref="EntryPointNotFoundException">The requested export does not exist.</exception>
    internal static IntPtr GetExport(IntPtr handle, string name)
    {
        var export = GetProcAddress(handle, name);
        if (export == IntPtr.Zero)
        {
            throw new EntryPointNotFoundException(name);
        }

        return export;
    }

    /// <summary>Loads a native library from a set of directories.</summary>
    /// <param name="libraryName">The library path or name.</param>
    /// <param name="searchPath">The directories to search, whose values are the search flags of Windows.</param>
    /// <returns>The loaded module handle.</returns>
    /// <exception cref="DllNotFoundException">The native library could not be loaded.</exception>
    private static IntPtr LoadWithSearchPath(string libraryName, DllImportSearchPath searchPath)
    {
        var handle = NativeMethods.LoadLibraryEx(libraryName, IntPtr.Zero, searchPath);
        if (handle == IntPtr.Zero)
        {
            throw new DllNotFoundException($"Unable to load DLL '{libraryName}': {new NativeWin32Exception(Marshal.GetLastWin32Error()).Message}");
        }

        return handle;
    }

    /// <summary>Gets a native export address.</summary>
    /// <param name="moduleHandle">The module handle.</param>
    /// <param name="procedureName">The export name.</param>
    /// <returns>The export address.</returns>
    private static IntPtr GetProcAddress(IntPtr moduleHandle, string procedureName)
    {
        var procedureNamePointer = Marshal.StringToHGlobalAnsi(procedureName);
        try
        {
            return NativeMethods.GetProcAddress(moduleHandle, procedureNamePointer);
        }
        finally
        {
            Marshal.FreeHGlobal(procedureNamePointer);
        }
    }

    /// <summary>Contains the native loader entry points.</summary>
    private static class NativeMethods
    {
        /// <summary>Loads a native module.</summary>
        /// <param name="fileName">The module file name.</param>
        /// <param name="reserved">Reserved, always zero.</param>
        /// <param name="flags">The directories to search, or zero for the default search of Windows.</param>
        /// <returns>The loaded module handle.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [DllImport("kernel32.dll", EntryPoint = "LoadLibraryExW", SetLastError = true, CharSet = CharSet.Unicode)]
        internal static extern IntPtr LoadLibraryEx([MarshalAs(UnmanagedType.LPWStr)] string fileName, IntPtr reserved, DllImportSearchPath flags);

        /// <summary>Gets a native export address.</summary>
        /// <param name="moduleHandle">The module handle.</param>
        /// <param name="procedureName">The export name.</param>
        /// <returns>The export address.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Ansi)]
        internal static extern IntPtr GetProcAddress(IntPtr moduleHandle, IntPtr procedureName);
    }
}
#endif
