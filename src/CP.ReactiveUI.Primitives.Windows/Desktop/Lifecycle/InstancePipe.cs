// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using System.IO.Pipes;
using System.Security.AccessControl;
using System.Security.Principal;
using Windows.Win32.Foundation;
using Windows.Win32.Security;
using Windows.Win32.Storage.FileSystem;
using Windows.Win32.System.Pipes;

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Lifecycle;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Lifecycle;
#endif

/// <summary>Names, creates and checks the pipe of a <see cref="SingleInstance" />, which is also the lock.</summary>
/// <remarks>Windows lets only one process create a pipe with one instance.</remarks>
#if NETFRAMEWORK
internal static class InstancePipe
#else
internal static partial class InstancePipe
#endif
{
    /// <summary>The start of every pipe name.</summary>
    private const string Prefix = "CP.SingleInstance.";

    /// <summary>The place of the pipes of this computer.</summary>
    private const string PipeDirectory = @"\\.\pipe\";

    /// <summary>The space for data from a client that the server did not read yet, in bytes.</summary>
    private const uint InputBufferSize = 4096;

    /// <summary>
    /// The space for data from the server that a client did not read yet, in bytes. All messages of the server fit, so a client that
    /// does not read never blocks a write of the server.
    /// </summary>
    private const uint OutputBufferSize = 64;

    /// <summary>The direction and the options of the pipe. Windows refuses a second pipe with this name.</summary>
    private const FILE_FLAGS_AND_ATTRIBUTES OpenMode =
        FILE_FLAGS_AND_ATTRIBUTES.PIPE_ACCESS_DUPLEX | FILE_FLAGS_AND_ATTRIBUTES.FILE_FLAG_OVERLAPPED | FILE_FLAGS_AND_ATTRIBUTES.FILE_FLAG_FIRST_PIPE_INSTANCE;

    /// <summary>The pipe transmits bytes. Windows refuses clients of other computers, which can sign in as the same user.</summary>
    private const NAMED_PIPE_MODE PipeMode = NAMED_PIPE_MODE.PIPE_TYPE_BYTE | NAMED_PIPE_MODE.PIPE_REJECT_REMOTE_CLIENTS;

    /// <summary>
    /// Creates the name of the pipe. Pipe names are valid for the whole computer, so the name has the user and, when necessary, the
    /// session.
    /// </summary>
    /// <param name="applicationId">The name of the application.</param>
    /// <param name="scope">Which starts share one instance.</param>
    /// <param name="userSid">The security identifier of the user.</param>
    /// <param name="sessionId">The Windows session.</param>
    /// <returns>The name.</returns>
    /// <exception cref="ArgumentOutOfRangeException">The scope is unknown.</exception>
    internal static string CreateName(string applicationId, SingleInstanceScope scope, string userSid, int sessionId) => scope switch
    {
        SingleInstanceScope.Session => $"{Prefix}{applicationId}.{userSid}.{sessionId.ToString(System.Globalization.CultureInfo.InvariantCulture)}",
        SingleInstanceScope.User => $"{Prefix}{applicationId}.{userSid}",
        _ => throw new ArgumentOutOfRangeException(nameof(scope), scope, "The scope is unknown."),
    };

    /// <summary>Creates the pipe, which only the user can open, and only on this computer.</summary>
    /// <param name="name">The name.</param>
    /// <param name="user">The user of this process.</param>
    /// <returns>The pipe, or <see langword="null" /> when the name is in use.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static NamedPipeServerStream? TryCreate(string name, SecurityIdentifier user) => TryCreate(CreateRequest(name, user));

    /// <summary>Creates a pipe with one instance.</summary>
    /// <param name="request">The pipe.</param>
    /// <returns>The pipe, or <see langword="null" /> when the name is in use.</returns>
    /// <exception cref="NativeWin32Exception">Windows cannot create the pipe.</exception>
    internal static unsafe NamedPipeServerStream? TryCreate(InstancePipeRequest request)
    {
        SafePipeHandle handle;
        int error;
        fixed (byte* descriptor = request.SecurityDescriptor.AsSpan())
        {
            SECURITY_ATTRIBUTES attributes = new() { nLength = (uint)sizeof(SECURITY_ATTRIBUTES), lpSecurityDescriptor = descriptor };
            handle = NativeMethods.CreateNamedPipe(request.Path, request.OpenMode, request.PipeMode, 1, request.OutputBufferSize, request.InputBufferSize, 0, &attributes);
            error = Marshal.GetLastWin32Error();
        }

        if (!handle.IsInvalid)
        {
            return new(PipeDirection.InOut, isAsync: true, isConnected: false, handle);
        }

        return IsNameInUse(error) ? null : throw new NativeWin32Exception(error);
    }

    /// <summary>Describes the pipe of a <see cref="SingleInstance" />.</summary>
    /// <param name="name">The name.</param>
    /// <param name="user">The user of this process.</param>
    /// <returns>The description.</returns>
    internal static InstancePipeRequest CreateRequest(string name, SecurityIdentifier user)
    {
        // Without the owner, the Administrators group would own the pipe of an elevated process.
        var security = new PipeSecurity();
        security.SetOwner(user);
        security.AddAccessRule(new(user, PipeAccessRights.FullControl, AccessControlType.Allow));

        // NamedPipeClientStream normalizes its name in the same way.
        return new(Path.GetFullPath(PipeDirectory + name), OpenMode, PipeMode, OutputBufferSize, InputBufferSize, security.GetSecurityDescriptorBinaryForm());
    }

    /// <summary>Decides whether a creation failed because the pipe exists. Microsoft documents only the refused access.</summary>
    /// <param name="error">The Windows error of the creation.</param>
    /// <returns><see langword="true" /> when the pipe exists.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static bool IsNameInUse(int error) => (WIN32_ERROR)error is WIN32_ERROR.ERROR_ACCESS_DENIED or WIN32_ERROR.ERROR_PIPE_BUSY;

    /// <summary>Checks that a pipe belongs to the user of this process, so that no other user gets the arguments.</summary>
    /// <param name="owner">The owner of the pipe.</param>
    /// <param name="user">The user of this process.</param>
    /// <exception cref="UnauthorizedAccessException">Another user owns the pipe.</exception>
    internal static void VerifyOwner(IdentityReference? owner, SecurityIdentifier user)
    {
        if (!user.Equals(owner))
        {
            throw new UnauthorizedAccessException("Another user holds the name of the application.");
        }
    }

    /// <summary>
    /// Disconnects a client that connected between the creation of the pipe and the first wait. .NET does not know this client, and it
    /// can never wait for another one when this client has left already.
    /// </summary>
    /// <param name="server">The new pipe.</param>
    /// <returns><see langword="true" /> when the pipe is ready for the first wait.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static bool DisconnectEarlyClient(NamedPipeServerStream server) => NativeMethods.DisconnectNamedPipe(server.SafePipeHandle);

    /// <summary>The native functions of the pipe.</summary>
#if NETFRAMEWORK
    private static class NativeMethods
#else
    private static partial class NativeMethods
#endif
    {
        /// <summary>Creates a pipe. The generated function of CsWin32 cannot be used, because it does not keep the Windows error.</summary>
        /// <param name="name">The full name.</param>
        /// <param name="openMode">The direction and the options.</param>
        /// <param name="pipeMode">The transmission, and which clients can connect.</param>
        /// <param name="maximumInstances">The largest number of instances.</param>
        /// <param name="outputBufferSize">The space for data from the server, in bytes.</param>
        /// <param name="inputBufferSize">The space for data from a client, in bytes.</param>
        /// <param name="defaultTimeout">How long a client waits when it gives no time, in milliseconds. Zero means 50.</param>
        /// <param name="attributes">The access rights.</param>
        /// <returns>The server end, which is invalid after a failure.</returns>
#if NETFRAMEWORK
        [DllImport("kernel32.dll", EntryPoint = "CreateNamedPipeW", ExactSpelling = true, CharSet = CharSet.Unicode, SetLastError = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static extern unsafe SafePipeHandle CreateNamedPipe(
            string name,
            FILE_FLAGS_AND_ATTRIBUTES openMode,
            NAMED_PIPE_MODE pipeMode,
            uint maximumInstances,
            uint outputBufferSize,
            uint inputBufferSize,
            uint defaultTimeout,
            SECURITY_ATTRIBUTES* attributes);
#else
        [LibraryImport("kernel32.dll", EntryPoint = "CreateNamedPipeW", StringMarshalling = StringMarshalling.Utf16, SetLastError = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static unsafe partial SafePipeHandle CreateNamedPipe(
            string name,
            FILE_FLAGS_AND_ATTRIBUTES openMode,
            NAMED_PIPE_MODE pipeMode,
            uint maximumInstances,
            uint outputBufferSize,
            uint inputBufferSize,
            uint defaultTimeout,
            SECURITY_ATTRIBUTES* attributes);
#endif

        /// <summary>Ends the connection of a client.</summary>
        /// <param name="pipe">The server end of the pipe.</param>
        /// <returns><see langword="true" /> on success.</returns>
#if NETFRAMEWORK
        [DllImport("kernel32.dll", SetLastError = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static extern bool DisconnectNamedPipe(SafePipeHandle pipe);
#else
        [LibraryImport("kernel32.dll", SetLastError = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static partial bool DisconnectNamedPipe(SafePipeHandle pipe);
#endif
    }
}
