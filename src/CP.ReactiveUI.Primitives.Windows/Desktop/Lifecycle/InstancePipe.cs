// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using System.IO.Pipes;
using System.Security.AccessControl;
using System.Security.Principal;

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

    /// <summary>The space for data from a client that the server did not read yet, in bytes.</summary>
    private const int InputBufferSize = 4096;

    /// <summary>
    /// The space for data from the server that a client did not read yet, in bytes. All messages of the server fit, so a client that
    /// does not read never blocks a write of the server.
    /// </summary>
    private const int OutputBufferSize = 64;

    /// <summary>The result code of an exception for ERROR_PIPE_BUSY: the only instance of the pipe exists already.</summary>
    private const int PipeBusy = unchecked((int)0x800700E7);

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

    /// <summary>Creates the pipe, which only the user can open.</summary>
    /// <param name="name">The name.</param>
    /// <param name="user">The user of this process.</param>
    /// <returns>The pipe, or <see langword="null" /> when the name is in use.</returns>
    internal static NamedPipeServerStream? TryCreate(string name, SecurityIdentifier user)
    {
        // Without the owner, the Administrators group would own the pipe of an elevated process.
        var security = new PipeSecurity();
        security.SetOwner(user);
        security.AddAccessRule(new(user, PipeAccessRights.FullControl, AccessControlType.Allow));
        try
        {
#if NETFRAMEWORK
            return new(name, PipeDirection.InOut, 1, PipeTransmissionMode.Byte, PipeOptions.Asynchronous, InputBufferSize, OutputBufferSize, security);
#else
            return NamedPipeServerStreamAcl.Create(
                name,
                PipeDirection.InOut,
                1,
                PipeTransmissionMode.Byte,
                PipeOptions.Asynchronous,
                InputBufferSize,
                OutputBufferSize,
                security);
#endif
        }
        catch (Exception exception) when (IsNameInUse(exception))
        {
            return null;
        }
    }

    /// <summary>Decides whether a creation failed because the pipe exists. Microsoft documents only the refused access.</summary>
    /// <param name="exception">The exception of the creation.</param>
    /// <returns><see langword="true" /> when the pipe exists.</returns>
    internal static bool IsNameInUse(Exception exception) =>
        exception is UnauthorizedAccessException || (exception is IOException && exception.HResult == PipeBusy);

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
