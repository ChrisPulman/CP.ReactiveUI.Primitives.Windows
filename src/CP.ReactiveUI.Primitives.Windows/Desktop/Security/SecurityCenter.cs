// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Security;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Security;
#endif

/// <summary>Reads and observes the protection of this computer as Windows Security shows it.</summary>
/// <remarks>
/// Only the client editions of Windows have a Security Center. On Windows Server, all values are null and
/// <see cref="SecurityCenterStatus.IsAvailable"/> is false. No rights, no window and no message loop are needed.
/// </remarks>
public static class SecurityCenter
{
    /// <summary>The value WSC_SECURITY_PROVIDER_FIREWALL.</summary>
    private const uint FirewallProvider = 0x1;

    /// <summary>The value WSC_SECURITY_PROVIDER_AUTOUPDATE_SETTINGS.</summary>
    private const uint AutomaticUpdatesProvider = 0x2;

    /// <summary>The value WSC_SECURITY_PROVIDER_ANTIVIRUS.</summary>
    private const uint AntivirusProvider = 0x4;

    /// <summary>The value WSC_SECURITY_PROVIDER_INTERNET_SETTINGS.</summary>
    private const uint InternetSettingsProvider = 0x10;

    /// <summary>The value WSC_SECURITY_PROVIDER_USER_ACCOUNT_CONTROL.</summary>
    private const uint UserAccountControlProvider = 0x20;

    /// <summary>The Security Center of this computer.</summary>
    private static readonly WindowsSecurityCenterApi Api = new();

    /// <summary>Reads the current state.</summary>
    /// <returns>The state.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static SecurityCenterStatus Capture() => Capture(Api);

    /// <summary>Observes the state. The current state comes first.</summary>
    /// <returns>A cold stream. Without a Security Center it delivers one state that is not available, and completes during the subscription.</returns>
    /// <remarks>
    /// With a Security Center, all states arrive on a thread pool thread, also the first one, which comes shortly after the subscription.
    /// Equal states are not repeated. While its service does not run, the values are null.
    /// </remarks>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static IObservable<SecurityCenterStatus> Observe() => ReactiveSignal.Create<SecurityCenterStatus>(static observer => Watch(Api, observer));

    /// <summary>Reads the current state.</summary>
    /// <param name="api">The Security Center functions.</param>
    /// <returns>The state.</returns>
    internal static SecurityCenterStatus Capture(ISecurityCenterApi api) => new(
        (SecurityHealth?)api.GetHealth(FirewallProvider),
        (SecurityHealth?)api.GetHealth(AntivirusProvider),
        (SecurityHealth?)api.GetHealth(AutomaticUpdatesProvider),
        (SecurityHealth?)api.GetHealth(InternetSettingsProvider),
        (SecurityHealth?)api.GetHealth(UserAccountControlProvider));

    /// <summary>Delivers the state after the registration and after each change.</summary>
    /// <param name="api">The Security Center functions.</param>
    /// <param name="observer">The observer that receives the states.</param>
    /// <returns>The subscription.</returns>
    internal static IDisposable Watch(ISecurityCenterApi api, IObserver<SecurityCenterStatus> observer)
    {
        SnapshotSubscription<SecurityCenterStatus> subscription = new(
            observer,
            (out SecurityCenterStatus status) =>
            {
                status = Capture(api);
                return true;
            },
            EqualityComparer<SecurityCenterStatus>.Default);
        if (api.Register(subscription.Signal) is not { } registration)
        {
            if (GuardedDelivery.TryNext(observer, Capture(api)))
            {
                GuardedDelivery.Completed(observer);
            }

            return EmptyDisposable.Instance;
        }

        subscription.Attach(registration);
        subscription.Signal();
        return subscription;
    }
}
