// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace CP.ReactiveUI.Primitives.Windows.Native.Kernel.Enums;

/// <summary>
///     The directories to search. This parameter can be any combination of the following values.
///     See <a href="https://msdn.microsoft.com/en-us/library/windows/desktop/hh310515(v=vs.85).aspx">SetDefaultDllDirectories function</a>
/// </summary>
[Flags]
public enum DefaultDllDirectories
{
    /// <summary>If this value is used, the application's installation directory is searched.</summary>
    None = 0,

    /// <summary>If this value is used, the application's installation directory is searched.</summary>
    SearchApplicationDirectory = 1 << 9,

    /// <summary>If this value is used, any path explicitly added using the AddDllDirectory or SetDllDirectory function is searched.</summary>
    SearchUserDirectories = 1 << 10,

    /// <summary>If this value is used, %windows%\system32 is searched.</summary>
    SearchSystem32Directory = 1 << 11,

    /// <summary>
    /// This value is a combination of LOAD_LIBRARY_SEARCH_APPLICATION_DIR, LOAD_LIBRARY_SEARCH_SYSTEM32, and LOAD_LIBRARY_SEARCH_USER_DIRS.
    /// This value represents the recommended maximum number of directories an application should include in its DLL search path.
    /// </summary>
    SearchDefaultDirectories = 1 << 12,
}
