// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CP.ReactiveUI.Primitives.Windows.Native.Kernel.Enums;

namespace CP.ReactiveUI.Primitives.Windows.Native.Kernel;

/// <summary>Composes the Kernel32 operations used by managed wrappers.</summary>
internal sealed class Kernel32Operations
{
    /// <summary>Gets or sets the logical-drive enumeration operation.</summary>
    internal Func<string[]> GetLogicalDrives { get; set; } = Environment.GetLogicalDrives;

    /// <summary>Gets or sets the default-DLL-directory operation.</summary>
    internal required Func<DefaultDllDirectories, bool> SetDefaultDllDirectories { get; set; }

    /// <summary>Gets or sets the DLL-directory operation.</summary>
    internal required Func<string, bool> SetDllDirectory { get; set; }

    /// <summary>Gets or sets the console-allocation operation.</summary>
    internal required Func<bool> AllocConsole { get; set; }

    /// <summary>Gets or sets the console-attachment operation.</summary>
    internal required Func<uint, bool> AttachConsole { get; set; }

    /// <summary>Gets or sets the console-detaching operation.</summary>
    internal Func<bool> FreeConsole { get; set; }

    /// <summary>Gets or sets the operation that reads the last Win32 error.</summary>
    internal Func<int> GetLastError { get; set; } = Marshal.GetLastWin32Error;

    /// <summary>Gets or sets the operation that reads the size of a global memory object.</summary>
    internal Func<IntPtr, nuint> GlobalSize { get; set; }

    /// <summary>Gets or sets the operation that frees a global memory object.</summary>
    internal Func<IntPtr, IntPtr> GlobalFree { get; set; }

    /// <summary>Gets or sets the handle-closing operation.</summary>
    internal required Func<IntPtr, bool> CloseHandle { get; set; }

    /// <summary>Gets or sets the process-opening operation.</summary>
    internal required Func<ProcessAccessRights, bool, int, IntPtr> OpenProcess { get; set; }

    /// <summary>Gets or sets the DOS-device-query operation.</summary>
    internal required QueryDosDeviceOperation QueryDosDevice { get; set; }

    /// <summary>Gets or sets the process-image-name-query operation.</summary>
    internal required QueryFullProcessImageNameOperation QueryFullProcessImageName { get; set; }

    /// <summary>Gets or sets the version-query operation.</summary>
    internal required GetVersionExOperation GetVersionEx { get; set; }

    /// <summary>Gets or sets the package-name-query operation.</summary>
    internal required GetPackageFullNameOperation GetPackageFullName { get; set; }
}
