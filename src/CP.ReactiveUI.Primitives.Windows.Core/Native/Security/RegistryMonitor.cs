// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using CP.ReactiveUI.Primitives.Windows.Native.Security.Enums;
using Microsoft.Win32;

namespace CP.ReactiveUI.Primitives.Windows.Native.Security;

/// <summary>Monitors registry keys for changes.</summary>
/// <remarks>
/// The watch does not depend on the thread that registers it on Windows 8 and later. Older versions also report a change
/// when that thread exits. The key is watched again before a change is reported, so a change that happens while the observer runs
/// is reported afterwards. A failure is delivered as a <see cref="Win32Exception"/> with the code that the registry function returned.
/// </remarks>
public static class RegistryMonitor
{
    /// <summary>The major version of Windows 8.</summary>
    private const int Windows8MajorVersion = 6;

    /// <summary>The minor version of Windows 8.</summary>
    private const int Windows8MinorVersion = 2;

    /// <summary>Create an observable to monitor for registry changes.</summary>
    /// <param name="hive">RegistryHive</param>
    /// <param name="subKey">string</param>
    /// <returns>Observable change notifications.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static IObservable<RxVoid> ObserveChanges(RegistryHive hive, string subKey) =>
        ObserveChanges(hive, subKey, null, RegistryNotifyFilter.ChangeLastSet);

    /// <summary>Create an observable to monitor for registry changes.</summary>
    /// <param name="hive">RegistryHive</param>
    /// <param name="subKey">string</param>
    /// <param name="registrationScheduler">Scheduler that runs the first registration, or null to watch the key before the subscription returns.</param>
    /// <returns>Observable change notifications.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static IObservable<RxVoid> ObserveChanges(
        RegistryHive hive,
        string subKey,
        ISequencer registrationScheduler) => ObserveChanges(hive, subKey, registrationScheduler, RegistryNotifyFilter.ChangeLastSet);

    /// <summary>Create an observable to monitor for registry changes.</summary>
    /// <param name="hive">RegistryHive</param>
    /// <param name="subKey">string</param>
    /// <param name="filter">Registry change filter.</param>
    /// <returns>Observable change notifications.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static IObservable<RxVoid> ObserveChanges(
        RegistryHive hive,
        string subKey,
        RegistryNotifyFilter filter) => ObserveChanges(hive, subKey, null, filter);

    /// <summary>Create an observable to monitor for registry changes.</summary>
    /// <param name="hive">RegistryHive</param>
    /// <param name="subKey">string</param>
    /// <param name="registrationScheduler">Scheduler that runs the first registration, or null to watch the key before the subscription returns.</param>
    /// <param name="filter">Registry change filter.</param>
    /// <returns>Observable change notifications.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static IObservable<RxVoid> ObserveChanges(
        RegistryHive hive,
        string subKey,
        ISequencer registrationScheduler,
        RegistryNotifyFilter filter) => ObserveChanges(new IntPtr((int)hive), subKey, registrationScheduler, filter);

    /// <summary>Create an observable to monitor for registry changes.</summary>
    /// <param name="key">IntPtr</param>
    /// <param name="subKey">string</param>
    /// <param name="registrationScheduler">Scheduler that runs the first registration, or null to watch the key before the subscription returns.</param>
    /// <param name="filter">Registry change filter.</param>
    /// <returns>Observable change notifications.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static IObservable<RxVoid> ObserveChanges(
        IntPtr key,
        string subKey,
        ISequencer registrationScheduler,
        RegistryNotifyFilter filter) =>
        Signal.CreateWithState(
            new(
                key,
                subKey,
                registrationScheduler,
                CreateNativeFilter(filter, WindowsRuntimeVersion.IsAtLeast(Windows8MajorVersion, Windows8MinorVersion, 0, 0))),
            static (RegistryObservationState state, IObserver<RxVoid> observer) =>
                state.Subscribe(observer));

    /// <summary>Creates the filter that is passed to the native registration.</summary>
    /// <param name="filter">The requested changes.</param>
    /// <param name="supportsThreadAgnostic">Whether Windows supports registrations that outlive their thread.</param>
    /// <returns>The native filter.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static RegistryNotifyFilter CreateNativeFilter(RegistryNotifyFilter filter, bool supportsThreadAgnostic) =>
        supportsThreadAgnostic ? filter | RegistryNotifyFilter.ThreadAgnostic : filter;

    /// <summary>State for a registry observation subscription.</summary>
    private sealed class RegistryObservationState
    {
        /// <summary>The registration scheduler.</summary>
        private readonly ISequencer _registrationScheduler;

        /// <summary>The registry hive key handle.</summary>
        private readonly IntPtr _key;

        /// <summary>The registry subkey.</summary>
        private readonly string _subKey;

        /// <summary>The registry change filter.</summary>
        private readonly RegistryNotifyFilter _filter;

        /// <summary>Initializes a new instance of the <see cref="RegistryMonitor.RegistryObservationState" /> class.</summary>
        /// <param name="key">The registry hive key handle.</param>
        /// <param name="subKey">The registry subkey.</param>
        /// <param name="registrationScheduler">The registration scheduler.</param>
        /// <param name="filter">The registry change filter.</param>
        internal RegistryObservationState(
            IntPtr key,
            string subKey,
            ISequencer registrationScheduler,
            RegistryNotifyFilter filter)
        {
            _key = key;
            _subKey = subKey;
            _registrationScheduler = registrationScheduler;
            _filter = filter;
        }

        /// <summary>Subscribes an observer to registry changes.</summary>
        /// <param name="observer">The observer.</param>
        /// <returns>The subscription.</returns>
        internal IDisposable Subscribe(IObserver<RxVoid> observer)
        {
            var result = Advapi32Api.RegOpenKeyEx(
                _key,
                _subKey,
                RegistryOpenOptions.None,
                RegistryKeySecurityAccessRights.QueryValue
                    | RegistryKeySecurityAccessRights.EnumerateSubKeys
                    | RegistryKeySecurityAccessRights.Notify
                    | RegistryKeySecurityAccessRights.ReadControl,
                out var registryKey);
            if (result != 0)
            {
                observer.OnError(new Win32Exception(result));
                return EmptyDisposable.Instance;
            }

            var watch = new RegistryKeyWatch(registryKey, _filter, observer);
            if (_registrationScheduler is null)
            {
                // The key is watched when Subscribe returns, so a value that is read afterwards is never older than an unreported change.
                watch.Start();
                return watch;
            }

            return new DisposableBag(_registrationScheduler.Schedule(watch.Start), watch);
        }
    }
}
