// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using System.Globalization;

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Verifies the changes of the system time and of the regional formats.</summary>
public sealed class EnvironmentTimeTests
{
    /// <summary>The first test time zone.</summary>
    private const string FirstZone = "First";

    /// <summary>The second test time zone.</summary>
    private const string SecondZone = "Second";

    /// <summary>The longest wait for the shared message window.</summary>
    private static readonly TimeSpan WaitTime = TimeSpan.FromSeconds(30);

    /// <summary>A time in the first test time zone.</summary>
    private static readonly DateTimeOffset FirstTime = new(2026, 1, 2, 3, 4, 5, TimeSpan.FromHours(1));

    /// <summary>Verifies each time message is reported, and a setting message only with another zone or offset.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SystemTimeChanges_ReportsTimeMessagesAndNewZonesAsync()
    {
        using var messages = new ManualObservable<WindowMessage>();
        var clock = (TimeZoneId: FirstZone, Now: FirstTime);
        var reads = 0;
        var changes = EnvironmentMonitor.CreateSystemTimeChanges(messages, () =>
        {
            reads++;
            return clock;
        });
        var observer = new CoreInteropCoverageTests.RecordingObserver<SystemTimeChange>();
        using var subscription = changes.Subscribe(observer);
        using var second = changes.Subscribe(static _ => { });

        messages.OnNext(new(0, WindowsMessages.WM_NULL, 0, 0));
        messages.OnNext(new(0, WindowsMessages.WM_WININICHANGE, 0, 0));
        await Assert.That(observer.Values).IsEmpty();
        await Assert.That(reads).IsEqualTo(Two);

        messages.OnNext(new(0, WindowsMessages.WM_TIMECHANGE, 0, 0));
        clock.TimeZoneId = SecondZone;
        messages.OnNext(new(0, WindowsMessages.WM_WININICHANGE, 0, 0));
        clock.Now = FirstTime.ToOffset(TimeSpan.FromHours(Two));
        messages.OnNext(new(0, WindowsMessages.WM_TIMECHANGE, 0, 0));
        messages.OnNext(new(0, WindowsMessages.WM_TIMECHANGE, 0, 0));

        SystemTimeChange[] expected = [new(FirstTime, FirstZone, false), new(FirstTime, SecondZone, true), new(clock.Now, SecondZone, true), new(clock.Now, SecondZone, false)];
        await Assert.That(observer.Values).IsEquivalentTo(expected);
        await Assert.That(reads).IsEqualTo(Six);
        messages.Complete();
        await Assert.That(observer.Completed).IsTrue();
    }

    /// <summary>Verifies only a setting message for the regional formats is reported, and the reader runs once for all observers.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task RegionChanges_OnlyForRegionalFormatsAsync()
    {
        using var messages = new ManualObservable<WindowMessage>();
        var culture = CultureInfo.GetCultureInfo("de-DE");
        var reads = 0;
        var changes = EnvironmentMonitor.CreateRegionChanges(messages, () =>
        {
            reads++;
            return culture;
        });
        var observer = new CoreInteropCoverageTests.RecordingObserver<CultureInfo>();
        using var subscription = changes.Subscribe(observer);
        using var second = changes.Subscribe(static _ => { });

        messages.OnNext(new(0, WindowsMessages.WM_WININICHANGE, 0, 0));
        Publish("Environment", WindowsMessages.WM_WININICHANGE);
        Publish("intl", WindowsMessages.WM_NULL);
        await Assert.That(reads).IsEqualTo(0);

        Publish("intl", WindowsMessages.WM_WININICHANGE);
        await Assert.That(observer.Values.Count).IsEqualTo(1);
        await Assert.That(observer.Values[0]).IsSameReferenceAs(culture);
        await Assert.That(reads).IsEqualTo(1);
        messages.Complete();
        await Assert.That(observer.Completed).IsTrue();

        void Publish(string area, WindowsMessages message)
        {
            var text = Marshal.StringToHGlobalUni(area);
            try
            {
                messages.OnNext(new(0, message, 0, text));
            }
            finally
            {
                Marshal.FreeHGlobal(text);
            }
        }
    }

    /// <summary>Verifies the current settings are read again. .NET otherwise keeps the time zone and the formats from their first use.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Readers_ForgetCachedValuesAsync()
    {
        var zone = TimeZoneInfo.Local;
        var culture = CultureInfo.CurrentCulture;

        _ = EnvironmentMonitor.ReadTime();

        await Assert.That(TimeZoneInfo.Local).IsNotSameReferenceAs(zone);
        await Assert.That(EnvironmentMonitor.ReadCulture()).IsNotSameReferenceAs(culture);
    }

    /// <summary>Verifies a failed shared window ends both streams with its error.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Changes_FailedWindow_ReportErrorAsync()
    {
        using var messages = new Signal<WindowMessage>();
        var time = new CoreInteropCoverageTests.RecordingObserver<SystemTimeChange>();
        var region = new CoreInteropCoverageTests.RecordingObserver<CultureInfo>();
        using var timeSubscription = EnvironmentMonitor.CreateSystemTimeChanges(messages, EnvironmentMonitor.ReadTime).Subscribe(time);
        using var regionSubscription = EnvironmentMonitor.CreateRegionChanges(messages, EnvironmentMonitor.ReadCulture).Subscribe(region);
        var failure = new InvalidOperationException("window");

        messages.OnError(failure);

        await Assert.That(time.Error).IsSameReferenceAs(failure);
        await Assert.That(region.Error).IsSameReferenceAs(failure);
    }

    /// <summary>Verifies an observer that throws ends alone.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Changes_ThrowingObservers_EndAloneAsync()
    {
        using var messages = new ManualObservable<WindowMessage>();
        await SharedStreamAssertions.ThrowingObserversEndAloneAsync(
            EnvironmentMonitor.CreateSystemTimeChanges(messages, EnvironmentMonitor.ReadTime),
            () => messages.OnNext(new(0, WindowsMessages.WM_TIMECHANGE, 0, 0)));
    }

    /// <summary>Verifies the real streams with messages to the shared window. This does not change the clock or the formats.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Changes_RealWindow_ReportCurrentValuesAsync()
    {
        var time = new CoreInteropCoverageTests.RecordingObserver<SystemTimeChange>();
        var region = new CoreInteropCoverageTests.RecordingObserver<CultureInfo>();
        using var timeSubscription = EnvironmentMonitor.ObserveSystemTimeChanges().Subscribe(time);
        using var regionSubscription = EnvironmentMonitor.ObserveRegionChanges().Subscribe(region);
        var window = new TaskCompletionSource<long>(TaskCreationOptions.RunContinuationsAsynchronously);
        using var handles = SharedMessageWindow.ObserveHandleChanges().Subscribe(handle => _ = handle != 0 && window.TrySetResult(handle));
        var target = (nint)await TaskTimeout.WithinAsync(window.Task, WaitTime);
        var area = Marshal.StringToHGlobalUni("intl");
        try
        {
            _ = User32.User32Api.SendMessage(target, WindowsMessages.WM_TIMECHANGE, IntPtr.Zero, IntPtr.Zero);
            _ = User32.User32Api.SendMessage(target, WindowsMessages.WM_WININICHANGE, IntPtr.Zero, area);
        }
        finally
        {
            Marshal.FreeHGlobal(area);
        }

        await Assert.That(time.Values.Exists(static change => change.TimeZoneId == TimeZoneInfo.Local.Id && !change.TimeZoneChanged)).IsTrue();
        await Assert.That(region.Values.Exists(static culture => culture.Equals(CultureInfo.CurrentCulture))).IsTrue();
    }
}
