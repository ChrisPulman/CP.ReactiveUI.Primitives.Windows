// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.UI.Shell.Common;

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Processes;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Processes;
#endif

/// <summary>Calls the shell functions of Windows.</summary>
#if NETFRAMEWORK
internal sealed unsafe class ShellLaunchApi : IShellLaunchApi
#else
internal sealed unsafe partial class ShellLaunchApi : IShellLaunchApi
#endif
{
    /// <inheritdoc />
    public ShellLaunchOutcome Execute(ShellLaunchRequest request)
    {
        // A string ends with a null character, which the native function needs. A missing or empty text gives a null pointer.
        fixed (char* verb = request.Verb.AsSpan(), file = request.Target.AsSpan(), parameters = request.Arguments.AsSpan(), directory = request.WorkingDirectory.AsSpan())
        {
            var info = new ShellExecuteInfo
            {
                Size = checked((uint)sizeof(ShellExecuteInfo)),
                Mask = request.Mask,
                Owner = (HWND)(IntPtr)request.OwnerHandle,
                Verb = verb,
                File = file,
                Parameters = parameters,
                Directory = directory,
                Show = (int)request.WindowState,
                IdentifierList = (HANDLE)request.Item,
            };
            var isStarted = NativeMethods.ShellExecuteEx(&info);
            var errorCode = Marshal.GetLastWin32Error();

            // Windows returns no handle when a running application opens the target. GetProcessId then returns zero.
            using SafeProcessHandle process = new(info.Process, ownsHandle: true);
            return new(isStarted, errorCode, PInvoke.GetProcessId(process));
        }
    }

    /// <inheritdoc />
    public HRESULT ParseName(string path, out IntPtr identifierList)
    {
        ITEMIDLIST* list = null;
        fixed (char* name = path.AsSpan())
        {
            var result = PInvoke.SHParseDisplayName(name, null, &list, 0, null);
            identifierList = (IntPtr)list;
            return result;
        }
    }

    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IntPtr FindLastIdentifier(IntPtr identifierList) => (IntPtr)PInvoke.ILFindLastID((ITEMIDLIST*)identifierList);

    /// <inheritdoc />
    public HRESULT OpenFolder(IntPtr folder, IntPtr[] items)
    {
        fixed (IntPtr* selection = items.AsSpan())
        {
            return PInvoke.SHOpenFolderAndSelectItems((ITEMIDLIST*)folder, checked((uint)items.Length), (ITEMIDLIST**)selection, 0);
        }
    }

    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Free(IntPtr identifierList) => PInvoke.ILFree((ITEMIDLIST*)identifierList);

    /// <summary>The native function that CsWin32 does not generate, because its structure depends on the processor architecture.</summary>
#if NETFRAMEWORK
    private static class NativeMethods
#else
    private static partial class NativeMethods
#endif
    {
        /// <summary>Opens a target.</summary>
        /// <param name="info">The launch, which receives the process handle.</param>
        /// <returns><see langword="true"/> when Windows opened the target. Otherwise the last native error tells why.</returns>
#if NETFRAMEWORK
        [DllImport("shell32.dll", EntryPoint = "ShellExecuteExW", SetLastError = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static extern bool ShellExecuteEx(ShellExecuteInfo* info);
#else
        [LibraryImport("shell32.dll", EntryPoint = "ShellExecuteExW", SetLastError = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static partial bool ShellExecuteEx(ShellExecuteInfo* info);
#endif
    }
}
