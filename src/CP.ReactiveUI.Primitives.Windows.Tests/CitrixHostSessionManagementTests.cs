// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CP.ReactiveUI.Primitives.Windows.Integrations.Citrix.Host;
using CitrixHostNativeMethods = CP.ReactiveUI.Primitives.Windows.Integrations.Citrix.Host.NativeMethods;

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Verifies the CCM and session notification observables of a Citrix host.</summary>
public sealed class CitrixHostSessionManagementTests
{
    /// <summary>The session of every operation.</summary>
    private const int SessionId = 42;

    /// <summary>The result code of a failed command.</summary>
    private const int FailureCode = 5;

    /// <summary>The window handle that is passed to replaced functions.</summary>
    private const int WindowHandle = 0x1234;

    /// <summary>The ERROR_MOD_NOT_FOUND code.</summary>
    private const int ModuleNotFoundError = 126;

    /// <summary>The LOAD_LIBRARY_SEARCH_SYSTEM32 flag.</summary>
    private const uint SearchSystem32 = 0x800U;

    /// <summary>Verifies that every subscription opens the installed SDK for one operation and releases it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task InstalledSdkRunsOneOperationForEachSubscriptionAsync()
    {
        using var querySdk = new FakeCcmSdk();
        using var disconnectSdk = new FakeCcmSdk { DisconnectResult = FailureCode };
        using var logoffSdk = new FakeCcmSdk();
        var sdks = new Queue<FakeCcmSdk>([querySdk, disconnectSdk, logoffSdk]);
        var information = new CoreInteropCoverageTests.RecordingObserver<CcmHostSessionInformationResult>();
        var disconnect = new CoreInteropCoverageTests.RecordingObserver<CcmHostOperationResult>();
        var logoff = new CoreInteropCoverageTests.RecordingObserver<CcmHostOperationResult>();
        var previous = CitrixHostSessionManagement.ExchangeNativeApi(() => sdks.Dequeue().Open());
        try
        {
            CitrixHostSessionManagement.CCMGetSessionInformation(SessionId).Subscribe(information).Dispose();
            CitrixHostSessionManagement.CCMDisconnectSession(SessionId).Subscribe(disconnect).Dispose();
            CitrixHostSessionManagement.CCMLogoffSession(SessionId).Subscribe(logoff).Dispose();
        }
        finally
        {
            _ = CitrixHostSessionManagement.ExchangeNativeApi(previous);
        }

        await Assert.That(GetOnlyValue(information).SessionInformation).IsEqualTo(querySdk.CreateExpectedInformation(SessionId));
        await Assert.That(information.Completed).IsTrue();
        await Assert.That(GetOnlyValue(disconnect)).IsEqualTo(new(SessionId, FailureCode));
        await Assert.That(disconnect.Completed).IsTrue();
        await Assert.That(GetOnlyValue(logoff)).IsEqualTo(new(SessionId, 0));
        await Assert.That(logoff.Completed).IsTrue();
        await Assert.That(querySdk.Calls[querySdk.Calls.Count - 1]).IsEqualTo("uninitialize");
        await Assert.That(string.Join("|", disconnectSdk.Calls)).IsEqualTo($"initialize {FakeCcmSdk.ConnectionName}|disconnect 42|uninitialize");
        await Assert.That(string.Join("|", logoffSdk.Calls)).IsEqualTo($"initialize {FakeCcmSdk.ConnectionName}|logoff 42|uninitialize");
        await Assert.That(querySdk.Module.IsClosed && disconnectSdk.Module.IsClosed && logoffSdk.Module.IsClosed).IsTrue();
        await Assert.That(static () => CitrixHostSessionManagement.ExchangeNativeApi(null)).Throws<ArgumentNullException>();
    }

    /// <summary>Verifies that a query uses the SDK that is installed on this computer, or reports that it is missing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task InstalledSdkAnswersAQueryOrIsReportedAsMissingAsync()
    {
        var isInstalled = IsSdkInstalled();
        var observer = new CoreInteropCoverageTests.RecordingObserver<CcmHostSessionInformationResult>();

        CitrixHostSessionManagement.CCMGetSessionInformation(SessionId).Subscribe(observer).Dispose();

        await Assert.That(observer.Error is FileNotFoundException).IsEqualTo(!isInstalled);
        await Assert.That(observer.Completed).IsEqualTo(observer.Error is null);
        await Assert.That(observer.Values.Count).IsEqualTo(observer.Completed ? 1 : 0);
    }

    /// <summary>Verifies that the failure of an adapter ends each observable without a value.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task AdapterFailureReachesTheObserverAsync()
    {
        var failure = new InvalidOperationException("The adapter is closed.");
        var api = new DelegatingCitrixCcmHostSessionApi(_ => throw failure, _ => throw failure, _ => throw failure);
        var information = new CoreInteropCoverageTests.RecordingObserver<CcmHostSessionInformationResult>();
        var disconnect = new CoreInteropCoverageTests.RecordingObserver<CcmHostOperationResult>();
        var logoff = new CoreInteropCoverageTests.RecordingObserver<CcmHostOperationResult>();

        CitrixHostSessionManagement.CCMGetSessionInformation(SessionId, api).Subscribe(information).Dispose();
        CitrixHostSessionManagement.CCMDisconnectSession(SessionId, api).Subscribe(disconnect).Dispose();
        CitrixHostSessionManagement.CCMLogoffSession(SessionId, api).Subscribe(logoff).Dispose();

        await Assert.That(information.Error).IsSameReferenceAs(failure);
        await Assert.That(information.Values.Count).IsEqualTo(0);
        await Assert.That(information.Completed).IsFalse();
        await Assert.That(disconnect.Error).IsSameReferenceAs(failure);
        await Assert.That(disconnect.Values.Count).IsEqualTo(0);
        await Assert.That(logoff.Error).IsSameReferenceAs(failure);
        await Assert.That(logoff.Values.Count).IsEqualTo(0);
    }

    /// <summary>Verifies that Windows registers a real window until the subscription ends, and that it can be registered again.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task WindowsRegistersAWindowForSessionNotificationsAsync()
    {
        using var form = new Form();
        var handle = form.Handle;
        var observer = new CoreInteropCoverageTests.RecordingObserver<WtsSessionNotificationRegistration>();

        CitrixHostSessionManagement.WTSRegisterSessionNotification(handle, WtsSessionNotificationScope.ThisSession).Subscribe(observer).Dispose();

        await Assert.That(GetOnlyValue(observer))
            .IsEqualTo(new(handle.ToInt64(), WtsSessionNotificationScope.ThisSession, Succeeded: true, LastError: 0));
        await Assert.That(observer.Error).IsNull();
        await Assert.That(NativeWtsSessionNotificationApi.Instance.WTSRegisterSessionNotification(handle, WtsSessionNotificationScope.ThisSession)).IsTrue();
        await Assert.That(NativeWtsSessionNotificationApi.Instance.WTSUnRegisterSessionNotification(handle)).IsTrue();
    }

    /// <summary>Verifies that the native adapter reports the error of the last Windows call.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task NativeAdapterReportsTheLastWindowsErrorAsync() =>
        await Assert.That(GetErrorOfMissingLibrary()).IsEqualTo(ModuleNotFoundError);

    /// <summary>Verifies that a delegating adapter registers a window with its scope and unregisters it on disposal.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task DelegatingAdapterOwnsTheRegistrationAsync()
    {
        var calls = new List<string>();
        var api = new DelegatingWtsSessionNotificationApi(
            (window, scope) =>
            {
                calls.Add($"register {window} {scope}");
                return true;
            },
            window =>
            {
                calls.Add($"unregister {window}");
                return true;
            },
            static () => FailureCode);
        var observer = new CoreInteropCoverageTests.RecordingObserver<WtsSessionNotificationRegistration>();

        var subscription = CitrixHostSessionManagement
            .WTSRegisterSessionNotification(new(WindowHandle), WtsSessionNotificationScope.AllSessions, api)
            .Subscribe(observer);
        await Assert.That(string.Join("|", calls)).IsEqualTo("register 4660 AllSessions");
        subscription.Dispose();

        await Assert.That(string.Join("|", calls)).IsEqualTo("register 4660 AllSessions|unregister 4660");
        await Assert.That(GetOnlyValue(observer)).IsEqualTo(new(WindowHandle, WtsSessionNotificationScope.AllSessions, Succeeded: true, LastError: 0));
        await Assert.That(observer.Completed).IsFalse();
    }

    /// <summary>Verifies that a refused registration completes with the error of the delegating adapter.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task DelegatingAdapterReportsARefusedRegistrationAsync()
    {
        var unregistered = 0;
        var api = new DelegatingWtsSessionNotificationApi(
            static (_, _) => false,
            _ =>
            {
                unregistered++;
                return true;
            },
            static () => FailureCode);
        var observer = new CoreInteropCoverageTests.RecordingObserver<WtsSessionNotificationRegistration>();

        CitrixHostSessionManagement
            .WTSRegisterSessionNotification(new(WindowHandle), WtsSessionNotificationScope.ThisSession, api)
            .Subscribe(observer)
            .Dispose();

        await Assert.That(GetOnlyValue(observer))
            .IsEqualTo(new(WindowHandle, WtsSessionNotificationScope.ThisSession, Succeeded: false, LastError: FailureCode));
        await Assert.That(observer.Completed).IsTrue();
        await Assert.That(unregistered).IsEqualTo(0);
    }

    /// <summary>Verifies that a delegating adapter needs all its functions.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task DelegatingAdapterNeedsItsFunctionsAsync()
    {
        await Assert.That(static () => new DelegatingWtsSessionNotificationApi(null, static _ => true, static () => 0)).Throws<ArgumentNullException>();
        await Assert.That(static () => new DelegatingWtsSessionNotificationApi(static (_, _) => true, null, static () => 0)).Throws<ArgumentNullException>();
        await Assert.That(static () => new DelegatingWtsSessionNotificationApi(static (_, _) => true, static _ => true, null)).Throws<ArgumentNullException>();
    }

    /// <summary>Determines whether the registered Citrix installation has the CCM SDK for this process.</summary>
    /// <returns><see langword="true" /> when the SDK module exists.</returns>
    private static bool IsSdkInstalled()
    {
        try
        {
            return File.Exists(NativeCitrixCcmHostSessionApi.ResolveDefaultSdkPath());
        }
        catch (FileNotFoundException)
        {
            return false;
        }
    }

    /// <summary>Gets the value of an observer that received one value.</summary>
    /// <typeparam name="T">The value type.</typeparam>
    /// <param name="observer">The observer.</param>
    /// <returns>The value.</returns>
    /// <exception cref="InvalidOperationException">The observer did not receive one value.</exception>
    private static T GetOnlyValue<T>(CoreInteropCoverageTests.RecordingObserver<T> observer) =>
        observer.Values.Count == 1 ? observer.Values[0] : throw new InvalidOperationException($"{observer.Values.Count} values were received.");

    /// <summary>Loads a library that does not exist and gets the error from the native adapter.</summary>
    /// <returns>The error code.</returns>
    private static int GetErrorOfMissingLibrary()
    {
        using var module = CitrixHostNativeMethods.LoadLibraryEx($"cp-{Guid.NewGuid():N}.dll", IntPtr.Zero, SearchSystem32);
        return NativeWtsSessionNotificationApi.Instance.GetLastError();
    }
}
