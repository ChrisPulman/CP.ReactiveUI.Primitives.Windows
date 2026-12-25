// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
using CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Processes;

namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files;
#else
using CP.ReactiveUI.Primitives.Windows.Desktop.Processes;

namespace CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files;
#endif

/// <summary>Registers the shared message window for shell changes and reads the messages that arrive for it.</summary>
internal sealed unsafe class ShellChangeRegistration : IDisposable
{
    /// <summary>
    /// The first message number of the registrations. The numbers from here to 0x9FFF are in the range that Windows leaves to applications
    /// (<c>WM_APP</c>, 0x8000 to 0xBFFF), and no other part of this library uses them on the shared window.
    /// </summary>
    private const uint FirstMessage = 0x9000;

    /// <summary>The number of message numbers. Each registration has its own, so none gets the messages of another one.</summary>
    private const uint MessageCount = 0x1000;

    /// <summary>The Windows error that is reported when Windows refuses a registration without a reason.</summary>
    private const int NotEnoughMemory = 8;

    /// <summary>The number of registrations until now.</summary>
    private static int _count;

    /// <summary>The message after which Explorer has forgotten the registration.</summary>
    private readonly uint _taskbarCreated = TaskbarCreatedMessage.GetIdentifier();

    /// <summary>Synchronizes the registration, which the thread of the window can renew while another thread ends it.</summary>
    private readonly Lock _gate = new();

    /// <summary>The native functions.</summary>
    private readonly IShellChangeApi _api;

    /// <summary>The requested changes.</summary>
    private readonly ShellChangeFilter _filter;

    /// <summary>The identifier list of the folder, or null for the whole shell.</summary>
    private readonly ShellIdentifierList? _folder;

    /// <summary>The registration, or zero.</summary>
    private uint _registration;

    /// <summary>Initializes a new instance of the <see cref="ShellChangeRegistration"/> class. It finds the folder, which can take a while in a network.</summary>
    /// <param name="api">The native functions.</param>
    /// <param name="filter">The requested changes.</param>
    internal ShellChangeRegistration(IShellChangeApi api, ShellChangeFilter filter)
    {
        _api = api;
        _filter = filter;
        _folder = filter.FolderName is { } name ? ComApartment.Run(ApartmentState.STA, () => new ShellIdentifierList(ShellLauncher.Api, name)) : null;
        Message = FirstMessage + (unchecked((uint)Interlocked.Increment(ref _count)) % MessageCount);
    }

    /// <summary>Gets the message number of this registration.</summary>
    internal uint Message { get; }

    /// <summary>Releases the identifier list. The window must be detached before.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Dispose() => _folder?.Dispose();

    /// <summary>Registers a new window.</summary>
    /// <param name="windowHandle">The window.</param>
    internal void Attach(long windowHandle)
    {
        lock (_gate)
        {
            Register((IntPtr)windowHandle);
        }
    }

    /// <summary>Ends the registration.</summary>
    internal void Detach()
    {
        lock (_gate)
        {
            _ = Unregister();
        }
    }

    /// <summary>Reads a message of the window, and delivers the change when the message belongs to this registration.</summary>
    /// <param name="message">The message.</param>
    /// <param name="observer">Receives the change, or the error when the registration could not be renewed.</param>
    internal void Receive(WindowMessage message, IObserver<ShellChange> observer)
    {
        var number = (uint)message.Msg;
        if (number == _taskbarCreated)
        {
            Renew(message.WindowHandle, observer);
            return;
        }

        if (number == Message
            && ShellChangeReader.Read(_api, message.WordParameter, unchecked((uint)message.LongParameter)) is { } change
            && _filter.Includes(change))
        {
            observer.OnNext(change);
        }
    }

    /// <summary>Registers the window again, because Explorer started again.</summary>
    /// <param name="windowHandle">The window.</param>
    /// <param name="observer">Receives the error when Windows refuses the registration.</param>
    private void Renew(IntPtr windowHandle, IObserver<ShellChange> observer)
    {
        try
        {
            lock (_gate)
            {
                if (Unregister())
                {
                    Register(windowHandle);
                }
            }
        }
        catch (Win32Exception exception)
        {
            observer.OnError(exception);
        }
    }

    /// <summary>Registers a window. The caller holds the gate.</summary>
    /// <param name="windowHandle">The window.</param>
    /// <exception cref="Win32Exception">Windows refused the registration.</exception>
    private void Register(IntPtr windowHandle)
    {
        // The root of the shell is an empty identifier list. It is only an end mark: an identifier with the size zero.
        ushort shell = 0;
        _registration = _api.Register(windowHandle, Message, _folder?.List ?? (IntPtr)(&shell), _filter);
        if (_registration == 0)
        {
            throw new Win32Exception(NotEnoughMemory);
        }
    }

    /// <summary>Ends the registration. The caller holds the gate.</summary>
    /// <returns><see langword="true"/> when there was one.</returns>
    private bool Unregister()
    {
        if (_registration == 0)
        {
            return false;
        }

        _ = _api.Unregister(_registration);
        _registration = 0;
        return true;
    }
}
