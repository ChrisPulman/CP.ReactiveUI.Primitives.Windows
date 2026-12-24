// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using CP.ReactiveUI.Primitives.Windows.Native.Security;
using CP.ReactiveUI.Primitives.Windows.Native.Security.Enums;
using Microsoft.Win32;
using RegistryChange = global::ReactiveUI.Primitives.RxVoid;

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Messaging;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Messaging;
#endif

/// <summary>Observes a value that depends on registry keys of the current user.</summary>
internal static class CurrentUserKeys
{
    /// <summary>The changes that can change a value: a new or deleted subkey, and a new, changed or deleted value.</summary>
    private const RegistryNotifyFilter Changes = RegistryNotifyFilter.ChangeName | RegistryNotifyFilter.ChangeLastSet;

    /// <summary>
    /// Observes a value that depends on keys of the current user and their subkeys. It creates missing keys, because Windows cannot
    /// watch them. The current value arrives during the subscription, and each different value arrives on a thread pool thread.
    /// </summary>
    /// <typeparam name="T">The value type.</typeparam>
    /// <param name="read">Reads the current value. Calls never overlap for one subscription.</param>
    /// <param name="subKeys">The paths below <c>HKEY_CURRENT_USER</c>.</param>
    /// <returns>A stream that never completes. It ends with a <see cref="NativeWin32Exception"/> when a key cannot be created or watched.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static IObservable<T> ObserveValue<T>(Func<T> read, params string[] subKeys) =>
        StateSignal.Create(ObserveChanges(subKeys), read, EqualityComparer<T>.Default);

    /// <summary>Observes the changes of all keys. The changes of different keys can overlap, which <see cref="StateSignal"/> accepts.</summary>
    /// <param name="subKeys">The paths below <c>HKEY_CURRENT_USER</c>.</param>
    /// <returns>The changes from now on. The first error ends the observation of all keys.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static IObservable<RegistryChange> ObserveChanges(string[] subKeys) =>
        ReactiveSignal.Create<RegistryChange>(observer =>
        {
            var registrations = new DisposableBag();
            try
            {
                foreach (var subKey in subKeys)
                {
                    Registry.CurrentUser.CreateSubKey(subKey).Dispose();
                    registrations.Add(RegistryMonitor.ObserveChanges(RegistryHive.CurrentUser, subKey, Changes).Subscribe(observer));
                }
            }
            catch (Exception exception)
            {
                observer.OnError(new NativeWin32Exception(NativeError.ToErrorCode(exception.HResult), exception.Message));
            }

            return registrations;
        });
}
