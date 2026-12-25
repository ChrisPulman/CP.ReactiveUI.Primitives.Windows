// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Keyboard;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Input.Keyboard;
#endif

/// <summary>Registers one hot key for each subscription. A shared stream around it makes sure that only one subscription is active.</summary>
/// <param name="request">The hot key.</param>
/// <param name="messages">The messages, delivered on the thread of the window.</param>
/// <param name="handles">The window handles, starting with the current one.</param>
/// <param name="getOperations">Gets the native operations.</param>
internal sealed class HotKeySource(
    HotKeyRequest request,
    IObservable<WindowMessage> messages,
    IObservable<long> handles,
    Func<HotKeyOperations> getOperations) : IObservable<HotKey>
{
    /// <summary>The registration of the last subscription, which can have ended.</summary>
    private HotKeyRegistration? _latest;

    /// <inheritdoc />
    public IDisposable Subscribe(IObserver<HotKey> observer)
    {
        HotKeyRegistration registration = new(request, observer, getOperations());

        // The last subscription ended, but another thread can still be on its way to release the keys. Windows must get this request first.
        Interlocked.Exchange(ref _latest, registration)?.Dispose();
        try
        {
            registration.Connect(messages, handles);
            return registration;
        }
        catch
        {
            registration.Dispose();
            throw;
        }
    }
}
