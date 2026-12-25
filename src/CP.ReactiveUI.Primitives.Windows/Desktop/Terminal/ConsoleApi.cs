// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using CP.ReactiveUI.Primitives.Windows.Native.Kernel;

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Terminal;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Terminal;
#endif

/// <summary>Calls the functions of Windows and .NET for a console.</summary>
#if NETFRAMEWORK
internal sealed class ConsoleApi : IConsoleApi
#else
internal sealed partial class ConsoleApi : IConsoleApi
#endif
{
    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool AttachToParent() => Kernel32Api.AttachConsole();

    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool Allocate() => Kernel32Api.AllocConsole();

    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Free() => _ = Kernel32Api.FreeConsole();

    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public uint GetFileType(int standardHandle) => NativeMethods.GetFileType(NativeMethods.GetStdHandle(standardHandle));

    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public uint GetInputCodePage() => NativeMethods.GetConsoleCP();

    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public uint GetOutputCodePage() => NativeMethods.GetConsoleOutputCP();

    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Stream OpenInput() => Console.OpenStandardInput();

    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Stream OpenOutput() => Console.OpenStandardOutput();

    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Stream OpenError() => Console.OpenStandardError();

    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void SetTitle(string title) => Console.Title = title;

    /// <summary>The native functions.</summary>
#if NETFRAMEWORK
    private static class NativeMethods
#else
    private static partial class NativeMethods
#endif
    {
        /// <summary>Gets a standard handle.</summary>
        /// <param name="standardHandle">The number of the handle.</param>
        /// <returns>The handle, which the caller does not own; zero or minus one when there is none.</returns>
#if NETFRAMEWORK
        [DllImport("kernel32.dll", ExactSpelling = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static extern IntPtr GetStdHandle(int standardHandle);
#else
        [LibraryImport("kernel32.dll")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static partial IntPtr GetStdHandle(int standardHandle);
#endif

        /// <summary>Gets the type of a file.</summary>
        /// <param name="file">The handle.</param>
        /// <returns>The type, or zero when it is not known.</returns>
#if NETFRAMEWORK
        [DllImport("kernel32.dll", ExactSpelling = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static extern uint GetFileType(IntPtr file);
#else
        [LibraryImport("kernel32.dll")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static partial uint GetFileType(IntPtr file);
#endif

        /// <summary>Gets the code page of the console for input.</summary>
        /// <returns>The code page, or zero without a console.</returns>
#if NETFRAMEWORK
        [DllImport("kernel32.dll", ExactSpelling = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static extern uint GetConsoleCP();
#else
        [LibraryImport("kernel32.dll")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static partial uint GetConsoleCP();
#endif

        /// <summary>Gets the code page of the console for output.</summary>
        /// <returns>The number of the code page, or zero when there is no console.</returns>
#if NETFRAMEWORK
        [DllImport("kernel32.dll", ExactSpelling = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static extern uint GetConsoleOutputCP();
#else
        [LibraryImport("kernel32.dll")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static partial uint GetConsoleOutputCP();
#endif
    }
}
