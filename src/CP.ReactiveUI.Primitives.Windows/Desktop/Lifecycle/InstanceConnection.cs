// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using System.IO.Pipes;

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Lifecycle;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Lifecycle;
#endif

/// <summary>
/// Receives one later start through the pipe of the running instance. The end of the connection comes from another thread when the
/// later start takes too long. .NET Framework cannot cancel a read of a pipe, but the end of the connection ends the read.
/// </summary>
/// <param name="pipe">The pipe with a connected client. This object disconnects the client once, and does not own the pipe.</param>
internal sealed class InstanceConnection(NamedPipeServerStream pipe) : IDisposable
{
    /// <summary>
    /// Synchronizes the start of each operation with the end of the connection. An operation that starts after the end would leave the
    /// pipe in a state in which .NET accepts no client any more.
    /// </summary>
    private readonly Lock _gate = new();

    /// <summary>Whether the connection has ended.</summary>
    private bool _isClosed;

    /// <summary>Ends the connection, which also ends a waiting read. The next client can then connect.</summary>
    public void Dispose()
    {
        lock (_gate)
        {
            if (_isClosed)
            {
                return;
            }

            _isClosed = true;
            _ = TryDisconnect();
        }
    }

    /// <summary>Receives the data of the later start and confirms it.</summary>
    /// <returns>The later start.</returns>
    internal async Task<InstanceActivation> ReceiveAsync()
    {
        await StartWrite(InstanceMessage.CreateGreeting(Kernel32Api.GetCurrentProcessId())).ConfigureAwait(false);
        var length = InstanceMessage.ReadLength(await ReadAsync(sizeof(int)).ConfigureAwait(false));
        var activation = InstanceMessage.Read(await ReadAsync(length).ConfigureAwait(false));
        await StartWrite([InstanceMessage.Acknowledgement]).ConfigureAwait(false);
        return activation;
    }

    /// <summary>Waits until the later start leaves, because the end of the connection deletes data that it did not read yet.</summary>
    /// <returns>A task that ends when the client left.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal Task WaitForClientExitAsync() => StartRead(new byte[1], 0);

    /// <summary>Reads data of a known length.</summary>
    /// <param name="count">The number of bytes.</param>
    /// <returns>The data.</returns>
    /// <exception cref="EndOfStreamException">The connection ended before.</exception>
    private async Task<byte[]> ReadAsync(int count)
    {
        var buffer = new byte[count];
        var position = 0;
        while (position < count)
        {
            var read = await StartRead(buffer, position).ConfigureAwait(false);
            position += read == 0 ? throw new EndOfStreamException() : read;
        }

        return buffer;
    }

    /// <summary>Starts a read unless the connection has ended.</summary>
    /// <param name="buffer">The buffer to fill.</param>
    /// <param name="offset">The first byte to write.</param>
    /// <returns>The number of bytes, or zero at the end of the connection.</returns>
    private Task<int> StartRead(byte[] buffer, int offset)
    {
        Task<int> operation;
        lock (_gate)
        {
            Throw.IfDisposed(_isClosed, this);
            operation = pipe.ReadAsync(buffer, offset, buffer.Length - offset);
        }

        return operation;
    }

    /// <summary>Starts a write unless the connection has ended.</summary>
    /// <param name="message">The data.</param>
    /// <returns>The operation.</returns>
    private Task StartWrite(byte[] message)
    {
        Task operation;
        lock (_gate)
        {
            Throw.IfDisposed(_isClosed, this);
            operation = pipe.WriteAsync(message, 0, message.Length);
        }

        return operation;
    }

    /// <summary>Disconnects the client. This can run on a timer, where an exception would end the process.</summary>
    /// <returns><see langword="false" /> when there is no client any more, or the pipe does not exist any more.</returns>
    private bool TryDisconnect()
    {
        try
        {
            pipe.Disconnect();
            return true;
        }
        catch (Exception exception) when (InstanceClient.IsConnectionFailure(exception))
        {
            return false;
        }
    }
}
