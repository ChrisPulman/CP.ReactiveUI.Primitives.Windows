// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.InteropServices;

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Verifies native notification ownership and payload lifetime.</summary>
public sealed class PowerSettingListenerTests
{
    /// <summary>The first message window handle.</summary>
    private const int OriginalWindow = 7;

    /// <summary>The replacement message window handle.</summary>
    private const int ReplacementWindow = 8;

    /// <summary>The number of registered settings per window.</summary>
    private const int SettingCount = 3;

    /// <summary>The native call that fails in the partial failure test.</summary>
    private const int FailureRegistration = 2;

    /// <summary>The GUID and DWORD header plus one DWORD value.</summary>
    private const int PayloadSize = 24;

    /// <summary>The native DWORD length offset.</summary>
    private const int LengthOffset = 16;

    /// <summary>The native DWORD value offset.</summary>
    private const int ValueOffset = 20;

    /// <summary>A payload length too short for a DWORD.</summary>
    private const int InvalidPayloadLength = 3;

    /// <summary>The maximum valid battery percentage.</summary>
    private const byte MaximumPercentage = 100;

    /// <summary>An unknown battery saver status.</summary>
    private const uint UnknownSaverValue = 2;

    /// <summary>An unknown power source.</summary>
    private const uint UnknownSourceValue = 99;

    /// <summary>The number of distinct windows exercised.</summary>
    private const int WindowCount = 2;

    /// <summary>Registration waits for a window and releases every acquired token once.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task Registration_TracksWindowAndDisposal()
    {
        using var messages = new Signal<WindowMessage>();
        using var handles = new BehaviorSignal<long>(0);
        var registered = new List<nint>();
        var released = new List<nint>();
        using (PowerSettingListener.ObserveCore(
            messages,
            handles,
            (_, _) =>
            {
                var token = (nint)(registered.Count + 1);
                registered.Add(token);
                return token;
            },
            released.Add).Subscribe(static _ => { }))
        {
            await Assert.That(registered.Count).IsEqualTo(0);
            handles.OnNext(OriginalWindow);
            handles.OnNext(OriginalWindow);
            await Assert.That(registered.Count).IsEqualTo(SettingCount);
            handles.OnNext(0);
            await Assert.That(released.Count).IsEqualTo(SettingCount);
            handles.OnNext(ReplacementWindow);
        }

        handles.OnNext(OriginalWindow);
        await Assert.That(registered.Count).IsEqualTo(SettingCount * WindowCount);
        await Assert.That(released.Count).IsEqualTo(SettingCount * WindowCount);
    }

    /// <summary>A partial native registration failure releases earlier tokens.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task Registration_PartialFailure_ReleasesTokens()
    {
        using var messages = new Signal<WindowMessage>();
        using var handles = new BehaviorSignal<long>(OriginalWindow);
        var count = 0;
        var released = new List<nint>();
        Exception failure = null;
        using var subscription = PowerSettingListener.ObserveCore(
            messages,
            handles,
            (_, _) =>
            {
                count++;
                return count == FailureRegistration ? throw new InvalidOperationException("Registration failure") : (nint)count;
            },
            released.Add).Subscribe(static _ => { }, error => failure = error);
        await Assert.That(count).IsEqualTo(FailureRegistration);
        await Assert.That(released.Count).IsEqualTo(1);
        await Assert.That(failure).IsTypeOf<InvalidOperationException>();
    }

    /// <summary>DWORD values are copied before native storage is overwritten or freed.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task Notification_CopiesPayloadAndIgnoresInvalidLength()
    {
        using var messages = new Signal<WindowMessage>();
        using var handles = new BehaviorSignal<long>(OriginalWindow);
        var changes = new List<PowerSettingChange>();
        using var subscription = PowerSettingListener.ObserveCore(messages, handles, static (_, _) => (nint)1, static _ => { }).Subscribe(changes.Add);
        var pointer = Marshal.AllocHGlobal(PayloadSize);
        try
        {
            Marshal.StructureToPtr(PowerSettingListener.PowerSourceSetting, pointer, false);
            Marshal.WriteInt32(pointer, LengthOffset, sizeof(uint));
            Marshal.WriteInt32(pointer, ValueOffset, (int)PowerSource.ShortTerm);
            messages.OnNext(new(OriginalWindow, WindowsMessages.WM_POWERBROADCAST, 0x8013, pointer));
            Marshal.WriteInt32(pointer, ValueOffset, 0);
            Marshal.WriteInt32(pointer, LengthOffset, InvalidPayloadLength);
            messages.OnNext(new(OriginalWindow, WindowsMessages.WM_POWERBROADCAST, 0x8013, pointer));
        }
        finally
        {
            Marshal.FreeHGlobal(pointer);
        }

        await Assert.That(changes.Count).IsEqualTo(1);
        await Assert.That(changes[0].Source).IsEqualTo(PowerSource.ShortTerm);
        await Assert.That(changes[0].BatteryPercentage).IsNull();
    }

    /// <summary>A replayed raw pointer is never read before native registrations exist.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task Notification_IgnoresStaleReplayBeforeRegistration()
    {
        using var messages = new BehaviorSignal<WindowMessage>(new(OriginalWindow, WindowsMessages.WM_POWERBROADCAST, 0x8013, (nint)1));
        using var handles = new BehaviorSignal<long>(OriginalWindow);
        var changes = new List<PowerSettingChange>();
        using var subscription = PowerSettingListener.ObserveCore(messages, handles, static (_, _) => (nint)1, static _ => { }).Subscribe(changes.Add);
        await Assert.That(changes.Count).IsEqualTo(0);
    }

    /// <summary>Unknown future DWORD values retain raw values without inventing typed state.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task TypedValues_ValidateNativeRanges()
    {
        await Assert.That(new PowerSettingChange(PowerSettingListener.BatteryPercentageSetting, MaximumPercentage).BatteryPercentage).IsEqualTo(MaximumPercentage);
        await Assert.That(new PowerSettingChange(PowerSettingListener.BatteryPercentageSetting, byte.MaxValue).BatteryPercentage).IsNull();
        await Assert.That(new PowerSettingChange(PowerSettingListener.BatterySaverSetting, 1).IsBatterySaverEnabled).IsTrue();
        await Assert.That(new PowerSettingChange(PowerSettingListener.BatterySaverSetting, UnknownSaverValue).IsBatterySaverEnabled).IsNull();
        await Assert.That(new PowerSettingChange(PowerSettingListener.PowerSourceSetting, UnknownSourceValue).Source).IsNull();
    }
}
