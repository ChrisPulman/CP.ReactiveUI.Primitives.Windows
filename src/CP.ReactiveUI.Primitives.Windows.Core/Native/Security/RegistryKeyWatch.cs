// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using CP.ReactiveUI.Primitives.Windows.Native.Security.Enums;

namespace CP.ReactiveUI.Primitives.Windows.Native.Security;

/// <summary>
/// Watches one registry key and reports its changes one after the other. A native registration reports only one change, so the
/// key is registered again before the observer runs. A change that happens while the observer runs is reported afterwards.
/// </summary>
/// <param name="key">The registry key, which this watch closes.</param>
/// <param name="filter">The native change filter.</param>
/// <param name="observer">The observer.</param>
internal sealed class RegistryKeyWatch(SafeRegistryHandle key, RegistryNotifyFilter filter, IObserver<RxVoid> observer) : IDisposable
{
    /// <summary>Keeps the key open during a registration. It is never held while the observer runs.</summary>
    private readonly Lock _gate = new();

    /// <summary>The event that Windows signals for a change. It stays signaled until the wait consumes it.</summary>
    private readonly AutoResetEvent _changed = new(initialState: false);

    /// <summary>The wait for the next change, or null before the first one.</summary>
    private RegisteredWaitHandle? _wait;

    /// <summary>Whether the watch has ended.</summary>
    private bool _isDisposed;

    /// <inheritdoc />
    public void Dispose()
    {
        lock (_gate)
        {
            _isDisposed = true;
            _ = _wait?.Unregister(null);
        }

        key.Dispose();
        _changed.Dispose();
    }

    /// <summary>Registers for the first change.</summary>
    internal void Start()
    {
        if (TryRegister(out var result))
        {
            Continue(result);
        }
    }

    /// <summary>Registers for the next change and then reports the current one.</summary>
    internal void Report()
    {
        if (!TryRegister(out var result))
        {
            return;
        }

        observer.OnNext(RxVoid.Default);
        Continue(result);
    }

    /// <summary>Registers for one change, unless the watch has ended.</summary>
    /// <param name="result">Receives the Win32 result code.</param>
    /// <returns>Whether the watch is active.</returns>
    private bool TryRegister(out int result)
    {
        lock (_gate)
        {
            result = _isDisposed
                ? 0
                : Advapi32Api.RegNotifyChangeKeyValue(key, watchSubtree: true, filter, _changed.SafeWaitHandle, asynchronous: true);
            return !_isDisposed;
        }
    }

    /// <summary>Waits for the registered change, or ends the stream when the registration failed.</summary>
    /// <param name="result">The Win32 result code of the registration.</param>
    private void Continue(int result)
    {
        if (result != 0)
        {
            observer.OnError(new Win32Exception(result));
            return;
        }

        lock (_gate)
        {
            if (_isDisposed)
            {
                return;
            }

            _ = _wait?.Unregister(null);
            _wait = ThreadPool.RegisterWaitForSingleObject(
                _changed,
                static (state, _) => ((RegistryKeyWatch)state!).Report(),
                this,
                -1,
                executeOnlyOnce: true);
        }
    }
}
