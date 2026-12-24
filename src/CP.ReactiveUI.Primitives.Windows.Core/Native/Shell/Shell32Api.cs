// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers.Binary;
using System.Runtime.CompilerServices;
using CP.ReactiveUI.Primitives.Windows.Native.Shell.Enums;
using CP.ReactiveUI.Primitives.Windows.Native.Shell.Structs;

namespace CP.ReactiveUI.Primitives.Windows.Native.Shell;

/// <summary>An API for Shell32 functionality.</summary>
#if NETFRAMEWORK
public static class Shell32Api
#else
public static partial class Shell32Api
#endif
{
    /// <summary>The icon index that requests the number of icons instead of an icon.</summary>
    private const int IconCountIndex = -1;

    /// <summary>Invokes an app-bar message operation.</summary>
    /// <param name="message">The app-bar message.</param>
    /// <param name="data">The native app-bar data.</param>
    /// <returns>The native result.</returns>
    internal delegate IntPtr AppBarMessageOperation(AppBarMessages message, ref AppBarData.NativeAppBarData data);

    /// <summary>Invokes an icon-extraction operation over native handle arrays.</summary>
    /// <param name="filePath">The source file.</param>
    /// <param name="iconIndex">The zero-based index of the first icon.</param>
    /// <param name="largeIconHandles">The address of the large icon handle array, or zero.</param>
    /// <param name="smallIconHandles">The address of the small icon handle array, or zero.</param>
    /// <param name="amountIcons">The number of handles that each array can hold.</param>
    /// <returns>The native result.</returns>
    internal delegate int ExtractIconsOperation(
        string filePath,
        int iconIndex,
        IntPtr largeIconHandles,
        IntPtr smallIconHandles,
        int amountIcons);

    /// <summary>Invokes a shell-file-information operation over pinned input and output buffers.</summary>
    /// <param name="path">The pinned path pointer.</param>
    /// <param name="fileAttributes">The file attributes.</param>
    /// <param name="fileInfo">The pinned native information buffer.</param>
    /// <param name="fileInfoSize">The native information buffer size.</param>
    /// <param name="flags">The shell information flags.</param>
    /// <returns>The native shell result.</returns>
    internal delegate IntPtr ShellFileInfoOperation(
        IntPtr path,
        ShellFileAttributeFlags fileAttributes,
        IntPtr fileInfo,
        uint fileInfoSize,
        ShellGetFileInfoFlags flags);

    /// <summary>Gets an AppBarData struct which describes the taskbar bounds.</summary>
    /// <returns>AppBarData.</returns>
    public static AppBarData TaskbarPosition
    {
        get
        {
            var appBarData = AppBarData.Create();
            _ = SendAppBarMessage(AppBarMessages.GetTaskbarPosition, ref appBarData);
            return appBarData;
        }
    }

    /// <summary>Gets the auto-hide and always-on-top state of the Windows taskbar.</summary>
    /// <returns>The taskbar state.</returns>
    public static AppBarStates TaskbarState
    {
        get
        {
            var appBarData = AppBarData.Create();
            var state = SendAppBarMessage(AppBarMessages.GetState, ref appBarData);
            return (AppBarStates)unchecked((int)state.ToInt64());
        }
    }

    /// <summary>Sets the auto-hide and always-on-top state of the Windows taskbar for the current user.</summary>
    /// <param name="state">The new taskbar state.</param>
    public static void SetTaskbarState(AppBarStates state)
    {
        var appBarData = AppBarData.Create();
        appBarData.State = state;
        _ = SendAppBarMessage(AppBarMessages.SetState, ref appBarData);
    }

    /// <summary>Registers a window as an app bar. Call <see cref="UnregisterAppBar" /> before the window is destroyed.</summary>
    /// <param name="windowHandle">The app-bar window handle.</param>
    /// <param name="callbackMessageIdentifier">The window message that the system sends to the window to notify it of app-bar events.</param>
    /// <returns><see langword="true" /> when the app bar is registered; <see langword="false" /> when an error occurs or the window is already registered.</returns>
    public static bool RegisterAppBar(IntPtr windowHandle, uint callbackMessageIdentifier)
    {
        var appBarData = AppBarData.Create();
        appBarData.SetWindowHandle(windowHandle);
        appBarData.CallbackMessageIdentifier = callbackMessageIdentifier;
        return SendAppBarMessage(AppBarMessages.New, ref appBarData) != IntPtr.Zero;
    }

    /// <summary>Removes the registration of an app bar.</summary>
    /// <param name="windowHandle">The app-bar window handle.</param>
    public static void UnregisterAppBar(IntPtr windowHandle)
    {
        var appBarData = AppBarData.Create();
        appBarData.SetWindowHandle(windowHandle);
        _ = SendAppBarMessage(AppBarMessages.Remove, ref appBarData);
    }

    /// <summary>Sends an appbar message to the system. See <a href="https://msdn.microsoft.com/en-us/library/windows/desktop/bb762108.aspx">SHAppBarMessage function</a>.</summary>
    /// <param name="message">Appbar message value to send.</param>
    /// <param name="data">Appbar data. The members that the message uses must be set; the system returns its results in the same value.</param>
    /// <returns>A message-dependent value.</returns>
    public static IntPtr SendAppBarMessage(AppBarMessages message, ref AppBarData data)
    {
        var nativeData = data.ToNative();
        var result = NativeMethods.AppBarMessage(message, ref nativeData);
        data.Apply(in nativeData);
        return result;
    }

    /// <summary>Gets the number of icons in an executable, DLL or icon file.</summary>
    /// <param name="filePath">Source file.</param>
    /// <returns>The number of icons, or zero when the file cannot be read.</returns>
    public static int GetIconCount(string filePath)
    {
        Throw.IfNull(filePath);
        return Math.Max(
            0,
            NativeMethods.ExtractIconEx(filePath, IconCountIndex, IntPtr.Zero, IntPtr.Zero, 0));
    }

    /// <summary>Gets one large and one small icon from a file. The caller must destroy each returned handle.</summary>
    /// <param name="filePath">Source file.</param>
    /// <param name="iconIndex">Zero-based icon index, or the negated resource identifier of the icon.</param>
    /// <param name="largeIconHandle">Large icon handle, or zero.</param>
    /// <param name="smallIconHandle">Small icon handle, or zero.</param>
    /// <param name="amountIcons">Number of icons to extract, which is 0 or 1.</param>
    /// <returns>The number of extracted icons, or -1 when the file cannot be read.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="amountIcons" /> is not 0 or 1.</exception>
    public static unsafe int ExtractIconEx(
        string filePath,
        int iconIndex,
        out IntPtr largeIconHandle,
        out IntPtr smallIconHandle,
        int amountIcons)
    {
        if (amountIcons is < 0 or > 1)
        {
            throw new ArgumentOutOfRangeException(
                nameof(amountIcons),
                amountIcons,
                "This overload extracts at most one icon of each size. Use the overload with arrays to extract more.");
        }

        var largeIcon = IntPtr.Zero;
        var smallIcon = IntPtr.Zero;
        var result = NativeMethods.ExtractIconEx(
            filePath,
            iconIndex,
            (IntPtr)(&largeIcon),
            (IntPtr)(&smallIcon),
            amountIcons);
        largeIconHandle = largeIcon;
        smallIconHandle = smallIcon;
        return result;
    }

    /// <summary>Gets consecutive icons from a file. The caller must destroy each returned handle.</summary>
    /// <param name="filePath">Source file.</param>
    /// <param name="iconIndex">Zero-based index of the first icon, or the negated resource identifier of the first icon.</param>
    /// <param name="largeIconHandles">Receives the large icon handles, or <see langword="null" /> to skip them.</param>
    /// <param name="smallIconHandles">Receives the small icon handles, or <see langword="null" /> to skip them.</param>
    /// <returns>The number of extracted icons, or -1 when the file cannot be read.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="filePath" /> is <see langword="null" />.</exception>
    /// <exception cref="ArgumentException">Both arrays are <see langword="null" />, or their lengths differ.</exception>
    public static unsafe int ExtractIconEx(
        string filePath,
        int iconIndex,
        IntPtr[] largeIconHandles,
        IntPtr[] smallIconHandles)
    {
        Throw.IfNull(filePath);
        var requestedHandles = largeIconHandles
            ?? smallIconHandles
            ?? throw new ArgumentException("At least one array is required.", nameof(largeIconHandles));
        if (smallIconHandles is not null && smallIconHandles.Length != requestedHandles.Length)
        {
            throw new ArgumentException("Both arrays must have the same length.", nameof(smallIconHandles));
        }

        if (requestedHandles.Length == 0)
        {
            return 0;
        }

        fixed (IntPtr* largeIcons = largeIconHandles)
        {
            fixed (IntPtr* smallIcons = smallIconHandles)
            {
                return NativeMethods.ExtractIconEx(
                    filePath,
                    iconIndex,
                    (IntPtr)largeIcons,
                    (IntPtr)smallIcons,
                    requestedHandles.Length);
            }
        }
    }

    /// <summary>Retrieves information about an object in the file system.</summary>
    /// <param name="path">Path to the file system object.</param>
    /// <param name="fileAttributes">File attributes.</param>
    /// <param name="fileInfo">
    /// Shell file information. When <paramref name="flags" /> contains <see cref="ShellGetFileInfoFlags.AttributeSpecified" />,
    /// its attributes on input are the requested attributes; use <see cref="ShellFileInfo.ForAttributes" /> to create the value.
    /// </param>
    /// <param name="fileInfoSize">Requested native shell file information buffer size, or zero to use the native structure size.</param>
    /// <param name="flags">Shell file information flags.</param>
    /// <returns>Native shell result.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static IntPtr SHGetFileInfo(
        string path,
        ShellFileAttributeFlags fileAttributes,
        ref ShellFileInfo fileInfo,
        uint fileInfoSize,
        ShellGetFileInfoFlags flags) =>
        NativeMethods.SHGetFileInfo(path, fileAttributes, ref fileInfo, fileInfoSize, flags);

    /// <summary>Gets the native buffer size required for shell file information.</summary>
    /// <param name="requestedSize">The caller-requested buffer size.</param>
    /// <param name="nativeSize">The minimum native structure size.</param>
    /// <returns>The larger of the requested and native structure sizes.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static uint GetShellFileInfoBufferSize(uint requestedSize, uint nativeSize) =>
        Math.Max(requestedSize, nativeSize);

    /// <summary>Overrides the app-bar message operation for deterministic tests.</summary>
    /// <param name="operation">The replacement operation.</param>
    /// <returns>A scope that restores the previous operation.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static IDisposable OverrideAppBarMessageOperationForTesting(AppBarMessageOperation operation) =>
        NativeMethods.OverrideAppBarMessageOperationForTesting(operation);

    /// <summary>Overrides the icon-extraction operation for deterministic tests.</summary>
    /// <param name="operation">The replacement operation.</param>
    /// <returns>A scope that restores the previous operation.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static IDisposable OverrideExtractIconsOperationForTesting(ExtractIconsOperation operation) =>
        NativeMethods.OverrideExtractIconsOperationForTesting(operation);

    /// <summary>Overrides the pinned shell-file-information operation for deterministic tests.</summary>
    /// <param name="operation">The replacement operation.</param>
    /// <returns>A scope that restores the previous operation.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static IDisposable OverrideShellFileInfoOperationForTesting(ShellFileInfoOperation operation) =>
        NativeMethods.OverrideShellFileInfoOperationForTesting(operation);

    /// <summary>Native shell32 entry points.</summary>
#if NETFRAMEWORK
    private static class NativeMethods
#else
    private static partial class NativeMethods
#endif
    {
        /// <summary>The number of bytes in a 32-bit native field.</summary>
        private const int UInt32Size = sizeof(uint);

        /// <summary>The shell display name character length.</summary>
        private const int DisplayNameCharLength = 260;

        /// <summary>The shell type name character length.</summary>
        private const int TypeNameCharLength = 80;

        /// <summary>The number of bytes in a UTF-16 character.</summary>
        private const int Utf16CharacterSize = sizeof(char);

        /// <summary>The shell file information display name byte length.</summary>
        private const int DisplayNameByteLength = DisplayNameCharLength * Utf16CharacterSize;

        /// <summary>The shell file information type name byte length.</summary>
        private const int TypeNameByteLength = TypeNameCharLength * Utf16CharacterSize;

        /// <summary>Stores the operation that sends an app-bar message.</summary>
        private static AppBarMessageOperation _appBarMessageOperation = InvokeAppBarMessage;

        /// <summary>Stores the operation that extracts icons.</summary>
        private static ExtractIconsOperation _extractIconsOperation = InvokeExtractIconEx;

        /// <summary>Stores the operation invoked for a pinned shell-information buffer.</summary>
        private static ShellFileInfoOperation _shellFileInfoOperation = InvokeShellFileInfo;

        /// <summary>Gets the shell file information icon index offset.</summary>
        private static int IconIndexOffset => IntPtr.Size;

        /// <summary>Gets the shell file information attributes offset.</summary>
        private static int AttributesOffset => checked(IconIndexOffset + UInt32Size);

        /// <summary>Gets the shell file information display name offset.</summary>
        private static int DisplayNameOffset => checked(AttributesOffset + UInt32Size);

        /// <summary>Gets the shell file information type name offset.</summary>
        private static int TypeNameOffset => checked(DisplayNameOffset + DisplayNameByteLength);

        /// <summary>Gets the shell file information native size.</summary>
        private static int NativeShellFileInfoSize => checked(TypeNameOffset + TypeNameByteLength);

        /// <summary>Extracts icons from a file, or counts them when both arrays are absent and the index is -1.</summary>
        /// <param name="filePath">Source file.</param>
        /// <param name="iconIndex">Icon index.</param>
        /// <param name="largeIconHandles">The address of the large icon handle array, or zero.</param>
        /// <param name="smallIconHandles">The address of the small icon handle array, or zero.</param>
        /// <param name="amountIcons">The number of handles that each array can hold.</param>
        /// <returns>The native result.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static int ExtractIconEx(
            string filePath,
            int iconIndex,
            IntPtr largeIconHandles,
            IntPtr smallIconHandles,
            int amountIcons) =>
            Volatile.Read(ref _extractIconsOperation)(
                filePath,
                iconIndex,
                largeIconHandles,
                smallIconHandles,
                amountIcons);

        /// <summary>Sends an appbar message to the system.</summary>
        /// <param name="message">Appbar message.</param>
        /// <param name="data">Appbar data.</param>
        /// <returns>Native result.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static IntPtr AppBarMessage(
            AppBarMessages message,
            ref AppBarData.NativeAppBarData data) =>
            Volatile.Read(ref _appBarMessageOperation)(message, ref data);

        /// <summary>Retrieves shell file information.</summary>
        /// <param name="path">Path or PIDL pointer represented as a string.</param>
        /// <param name="fileAttributes">File attributes.</param>
        /// <param name="fileInfo">Shell file information.</param>
        /// <param name="fileInfoSize">Shell file information size.</param>
        /// <param name="flags">Shell file information flags.</param>
        /// <returns>Native result.</returns>
        internal static unsafe IntPtr SHGetFileInfo(
            string path,
            ShellFileAttributeFlags fileAttributes,
            ref ShellFileInfo fileInfo,
            uint fileInfoSize,
            ShellGetFileInfoFlags flags)
        {
            var bufferSize = GetShellFileInfoBufferSize(
                fileInfoSize,
                checked((uint)NativeShellFileInfoSize));
            var nativeInfo = new byte[checked((int)bufferSize)];
            if ((flags & ShellGetFileInfoFlags.AttributeSpecified) != ShellGetFileInfoFlags.None)
            {
                BinaryPrimitives.WriteUInt32LittleEndian(
                    nativeInfo.AsSpan(AttributesOffset),
                    fileInfo.Attributes);
            }

            ref byte nativeInfoReference = ref MemoryMarshal.GetReference(nativeInfo.AsSpan());
            fixed (char* pathPointer = path)
            {
                fixed (byte* nativeInfoPointer = &nativeInfoReference)
                {
                    var result = Volatile.Read(ref _shellFileInfoOperation)(
                        (IntPtr)pathPointer,
                        fileAttributes,
                        (IntPtr)nativeInfoPointer,
                        bufferSize,
                        flags);
                    fileInfo = ToShellFileInfo(nativeInfo);
                    return result;
                }
            }
        }

        /// <summary>Overrides the app-bar message operation for deterministic tests.</summary>
        /// <param name="operation">The replacement operation.</param>
        /// <returns>A scope that restores the previous operation.</returns>
        internal static IDisposable OverrideAppBarMessageOperationForTesting(AppBarMessageOperation operation)
        {
            Throw.IfNull(operation);
            var previous = Interlocked.Exchange(ref _appBarMessageOperation, operation);
            return Scope.Create(
                previous,
                static value => Volatile.Write(ref _appBarMessageOperation, value));
        }

        /// <summary>Overrides the icon-extraction operation for deterministic tests.</summary>
        /// <param name="operation">The replacement operation.</param>
        /// <returns>A scope that restores the previous operation.</returns>
        internal static IDisposable OverrideExtractIconsOperationForTesting(ExtractIconsOperation operation)
        {
            Throw.IfNull(operation);
            var previous = Interlocked.Exchange(ref _extractIconsOperation, operation);
            return Scope.Create(
                previous,
                static value => Volatile.Write(ref _extractIconsOperation, value));
        }

        /// <summary>Overrides the pinned shell-file-information operation for deterministic tests.</summary>
        /// <param name="operation">The replacement operation.</param>
        /// <returns>A scope that restores the previous operation.</returns>
        internal static IDisposable OverrideShellFileInfoOperationForTesting(ShellFileInfoOperation operation)
        {
            Throw.IfNull(operation);
            var previous = Interlocked.Exchange(ref _shellFileInfoOperation, operation);
            return Scope.Create(
                previous,
                static value => Volatile.Write(ref _shellFileInfoOperation, value));
        }

        /// <summary>Invokes the native icon-extraction entry point.</summary>
        /// <param name="filePath">Source file.</param>
        /// <param name="iconIndex">Icon index.</param>
        /// <param name="largeIconHandles">The address of the large icon handle array, or zero.</param>
        /// <param name="smallIconHandles">The address of the small icon handle array, or zero.</param>
        /// <param name="amountIcons">The number of handles that each array can hold.</param>
        /// <returns>The native result.</returns>
#if NETFRAMEWORK
        [DllImport("shell32.dll", EntryPoint = "ExtractIconExW", CharSet = CharSet.Unicode)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        private static extern int InvokeExtractIconEx(
            string filePath,
            int iconIndex,
            IntPtr largeIconHandles,
            IntPtr smallIconHandles,
            int amountIcons);
#else
        [LibraryImport(
            "shell32.dll",
            EntryPoint = "ExtractIconExW",
            StringMarshalling = StringMarshalling.Utf16)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        private static partial int InvokeExtractIconEx(
            string filePath,
            int iconIndex,
            IntPtr largeIconHandles,
            IntPtr smallIconHandles,
            int amountIcons);
#endif

        /// <summary>Invokes the native app-bar message entry point.</summary>
        /// <param name="message">Appbar message.</param>
        /// <param name="data">Appbar data.</param>
        /// <returns>Native result.</returns>
        private static unsafe IntPtr InvokeAppBarMessage(
            AppBarMessages message,
            ref AppBarData.NativeAppBarData data)
        {
            fixed (AppBarData.NativeAppBarData* appBarData = &data)
            {
                return (
                    (delegate* unmanaged[Stdcall]<
                        AppBarMessages,
                        AppBarData.NativeAppBarData*,
                        IntPtr>)
                        (void*)Exports.AppBarMessage)(message, appBarData);
            }
        }

        /// <summary>Invokes the native shell-file-information entry point.</summary>
        /// <param name="path">The pinned path pointer.</param>
        /// <param name="fileAttributes">The file attributes.</param>
        /// <param name="fileInfo">The pinned native information buffer.</param>
        /// <param name="fileInfoSize">The native information buffer size.</param>
        /// <param name="flags">The shell information flags.</param>
        /// <returns>The native shell result.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static unsafe IntPtr InvokeShellFileInfo(
            IntPtr path,
            ShellFileAttributeFlags fileAttributes,
            IntPtr fileInfo,
            uint fileInfoSize,
            ShellGetFileInfoFlags flags) =>
            ((delegate* unmanaged[Stdcall]<
                char*,
                ShellFileAttributeFlags,
                void*,
                uint,
                ShellGetFileInfoFlags,
                IntPtr>)
                (void*)Exports.GetFileInfo)(
                (char*)path,
                fileAttributes,
                (void*)fileInfo,
                fileInfoSize,
                flags);

        /// <summary>Converts a native shell file information buffer to the public value.</summary>
        /// <param name="nativeInfo">The native shell file information buffer.</param>
        /// <returns>The public shell file information value.</returns>
        private static ShellFileInfo ToShellFileInfo(ReadOnlySpan<byte> nativeInfo)
        {
            var iconHandle = MemoryMarshal.Read<IntPtr>(nativeInfo.Slice(0));
            var iconIndex = MemoryMarshal.Read<int>(nativeInfo.Slice(IconIndexOffset));
            var attributes = MemoryMarshal.Read<uint>(nativeInfo.Slice(AttributesOffset));
            var displayName = ReadNullTerminatedUtf16(
                nativeInfo.Slice(DisplayNameOffset, DisplayNameByteLength));
            var typeName = ReadNullTerminatedUtf16(
                nativeInfo.Slice(TypeNameOffset, TypeNameByteLength));
            return new(iconHandle, iconIndex, attributes, displayName, typeName);
        }

        /// <summary>Reads a null-terminated UTF-16 string from bytes.</summary>
        /// <param name="bytes">The UTF-16 byte span.</param>
        /// <returns>The string up to the first null character.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static string ReadNullTerminatedUtf16(ReadOnlySpan<byte> bytes) =>
            NativeUtf16String.ReadNullTerminated(bytes);

        /// <summary>Holds the shell32 exports that are called through function pointers.</summary>
        private static class Exports
        {
            /// <summary>The SHAppBarMessage export pointer.</summary>
            internal static readonly IntPtr AppBarMessage = NativeLibrary.GetExport(
                LoadShell32(),
                "SHAppBarMessage");

            /// <summary>The SHGetFileInfo export pointer.</summary>
            internal static readonly IntPtr GetFileInfo = NativeLibrary.GetExport(
                LoadShell32(),
                "SHGetFileInfoW");

            /// <summary>Loads the system shell32 module.</summary>
            /// <returns>The module handle.</returns>
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            private static IntPtr LoadShell32() =>
                NativeLibrary.Load(Path.Combine(Environment.SystemDirectory, "shell32.dll"));
        }
    }
}
