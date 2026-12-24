// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using System.IO.Pipes;
using System.Security.Principal;

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Lifecycle;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Lifecycle;
#endif

/// <summary>Sends the arguments of a later start to the running instance.</summary>
internal static class InstanceClient
{
    /// <summary>The longest wait for a free pipe before the caller checks again whether the running instance still exists, in milliseconds.</summary>
    private const int ConnectMilliseconds = 50;

    /// <summary>Sends the arguments.</summary>
    /// <param name="name">The name of the pipe.</param>
    /// <param name="message">The message of <see cref="InstanceMessage.Create" />.</param>
    /// <param name="user">The user of this process.</param>
    /// <param name="allowForeground">Allows a process to bring its windows to the front.</param>
    /// <param name="limit">Ends the connection when the running instance does not answer.</param>
    /// <returns><see langword="true" /> when the running instance has the arguments; <see langword="false" /> when it ended or did not answer.</returns>
    /// <exception cref="UnauthorizedAccessException">Another user holds the name.</exception>
    internal static bool TryForward(string name, byte[] message, SecurityIdentifier user, Func<uint, bool> allowForeground, CancellationToken limit)
    {
        // Only an asynchronous pipe lets another thread end a waiting read. The running instance can identify this user, but not act as it.
        using var pipe = new NamedPipeClientStream(".", name, PipeDirection.InOut, PipeOptions.Asynchronous, TokenImpersonationLevel.Identification);
        try
        {
            pipe.Connect(ConnectMilliseconds);
#if NETFRAMEWORK
            using var registration = limit.Register(static state => ((NamedPipeClientStream)state!).Dispose(), pipe);
#else
            using var registration = limit.UnsafeRegister(static state => ((NamedPipeClientStream)state!).Dispose(), pipe);
#endif
            InstancePipe.VerifyOwner(pipe.GetAccessControl().GetOwner(typeof(SecurityIdentifier)), user);
            return Exchange(pipe, message, allowForeground);
        }
        catch (Exception exception) when (IsConnectionFailure(exception))
        {
            return false;
        }
    }

    /// <summary>Decides whether an exception means that the running instance ended, was busy, or did not answer in time.</summary>
    /// <param name="exception">The exception.</param>
    /// <returns><see langword="true" /> when a new attempt can succeed.</returns>
    internal static bool IsConnectionFailure(Exception exception) =>
        exception is IOException or TimeoutException or OperationCanceledException or InvalidOperationException;

    /// <summary>Exchanges the messages.</summary>
    /// <param name="pipe">The connected pipe.</param>
    /// <param name="message">The message to send.</param>
    /// <param name="allowForeground">Allows a process to bring its windows to the front.</param>
    /// <returns><see langword="true" /> when the running instance confirmed the message.</returns>
    private static bool Exchange(NamedPipeClientStream pipe, byte[] message, Func<uint, bool> allowForeground)
    {
        using var reader = new BinaryReader(pipe, Encoding.UTF8, leaveOpen: true);
        if (reader.ReadInt32() != InstanceMessage.Signature)
        {
            return false;
        }

        // The user just started this process, so it may bring a window to the front and can pass this right on. Windows refuses
        // it when another process has the right, and the running instance then only flashes in the taskbar.
        _ = allowForeground(reader.ReadUInt32());
        pipe.Write(message, 0, message.Length);
        return reader.ReadByte() == InstanceMessage.Acknowledgement;
    }
}
