// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using Windows.Win32.System.Com;
using Windows.Win32.System.Wmi;
#if REACTIVE_TEST_SHIM
using CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring;
#else
using CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring;
#endif

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Verifies CIM objects and enumerators are copied, and every native reference is released once.</summary>
public sealed class WmiObjectTests
{
    /// <summary>The fixture property.</summary>
    private const string PropertyName = "Name";

    /// <summary>The fixture value.</summary>
    private const string PropertyValue = "fixture";

    /// <summary>The number of fixture input parameters.</summary>
    private const int ParameterCount = 2;

    /// <summary>The status for an object without a security blanket.</summary>
    private const int NoInterface = unchecked((int)0x80004002);

    /// <summary>A status that rejects a security blanket.</summary>
    private const int ServerUnavailable = unchecked((int)0x800706BA);

    /// <summary>The number of ticks in a microsecond.</summary>
    private const long TicksPerMicrosecond = 10;

    /// <summary>The fixture wait in microseconds.</summary>
    private const int WaitMicroseconds = 1500;

    /// <summary>Verifies all properties are copied before the object is released.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DetachAndRelease_Properties_CopiesAndReleasesAsync()
    {
        using var native = new WbemObjectStub((PropertyName, PropertyValue, WmiValue.Text), ("Count", uint.MaxValue, WmiValue.UInt32));
        var row = Detach(native.Pointer);

        await Assert.That(row.Properties.Count).IsEqualTo(ParameterCount);
        await Assert.That(row.Properties["NAME"]).IsEqualTo(PropertyValue);
        await Assert.That(row.Properties["count"]).IsEqualTo(uint.MaxValue);
        await Assert.That(native.References).IsEqualTo(0);
    }

    /// <summary>Verifies a method without output has an empty row.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DetachAndRelease_NoObject_ReturnsEmptyRowAsync() =>
        await Assert.That(Detach(IntPtr.Zero).Properties).IsEmpty();

    /// <summary>Verifies a failed enumeration still releases the object.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DetachAndRelease_FailedEnumeration_ReleasesAsync()
    {
        using var native = new WbemObjectStub((PropertyName, PropertyValue, WmiValue.Text)) { FinalStatus = (int)WBEMSTATUS.WBEM_E_FAILED };

        await Assert.That(() => Detach(native.Pointer)).Throws<WindowsManagementException>();
        await Assert.That(native.References).IsEqualTo(0);
    }

    /// <summary>Verifies a value that contradicts its type fails and still releases the object.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DetachAndRelease_InvalidValue_ReleasesAsync()
    {
        using var native = new WbemObjectStub((PropertyName, PropertyValue, WmiValue.UInt64));

        await Assert.That(() => Detach(native.Pointer)).Throws<WindowsManagementException>();
        await Assert.That(native.References).IsEqualTo(0);
    }

    /// <summary>Verifies input parameters keep their variant types and declared CIM types.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task Fill_Parameters_WritesEachValueAsync()
    {
        using var native = new WbemObjectStub();
        Fill(native);

        await Assert.That(native.Writes.Count).IsEqualTo(ParameterCount);
        await Assert.That(native.Writes[0]).IsEqualTo("Timeout:VT_I4:0:0");
        await Assert.That(native.Writes[1]).IsEqualTo("Brightness:VT_UI1:0:0");
        await Assert.That(native.References).IsEqualTo(1);
    }

    /// <summary>Verifies a rejected input parameter is a provider failure.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task Fill_RejectedParameter_ThrowsAsync()
    {
        using var native = new WbemObjectStub { PutStatus = (int)WBEMSTATUS.WBEM_E_TYPE_MISMATCH };

        await Assert.That(() => Fill(native)).Throws<WindowsManagementException>();
        await Assert.That(native.Writes.Count).IsEqualTo(1);
    }

    /// <summary>Verifies an enumerator reports rows, timeouts, and completion, and rounds waits up.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task Read_NativeStatuses_ReportsProgressAsync()
    {
        using var native = new WbemObjectStub((PropertyName, PropertyValue, WmiValue.Text));
        using var rows = new WbemRowsStub(
            (0, native.Pointer),
            ((int)WBEMSTATUS.WBEM_S_TIMEDOUT, IntPtr.Zero),
            ((int)WBEMSTATUS.WBEM_S_FALSE, IntPtr.Zero),
            ((int)WBEMSTATUS.WBEM_E_INVALID_CLASS, IntPtr.Zero));
        using var reader = CreateReader(rows);
        var wait = TimeSpan.FromTicks(WaitMicroseconds * TicksPerMicrosecond);
        var first = reader.Read(wait);
        var second = reader.Read(wait);
        var third = reader.Read(TimeSpan.Zero);

        await Assert.That(first.Status).IsEqualTo(WmiReadStatus.Row);
        await Assert.That(first.Row!.Properties[PropertyName]).IsEqualTo(PropertyValue);
        await Assert.That(native.References).IsEqualTo(0);
        await Assert.That(second.Status).IsEqualTo(WmiReadStatus.TimedOut);
        await Assert.That(second.Row).IsNull();
        await Assert.That(third.Status).IsEqualTo(WmiReadStatus.Completed);
        await Assert.That(string.Join(",", rows.Timeouts)).IsEqualTo("2,2,0");
        await Assert.That(() => reader.Read(wait)).Throws<WindowsManagementException>();
    }

    /// <summary>Verifies an enumerator is released once.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task Dispose_ReaderTwice_ReleasesOnceAsync()
    {
        using var rows = new WbemRowsStub();
        var reader = CreateReader(rows);
        reader.Dispose();
        reader.Dispose();

        await Assert.That(rows.References).IsEqualTo(0);
    }

    /// <summary>Verifies only a proxy that cannot be secured is released.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ReleaseUnlessSecured_EachStatus_ProtectsProxyAsync()
    {
        using var native = new WbemObjectStub();
        ReleaseUnlessSecured(native, 0);
        ReleaseUnlessSecured(native, NoInterface);
        await Assert.That(native.References).IsEqualTo(1);

        await Assert.That(() => ReleaseUnlessSecured(native, ServerUnavailable)).Throws<WindowsManagementException>();
        await Assert.That(native.References).IsEqualTo(0);
    }

    /// <summary>Verifies an object in this process needs no security blanket.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task Secure_LocalObject_KeepsReferenceAsync()
    {
        using var native = new WbemObjectStub();
        _ = WmiApartment.Run(() => Secure(native));

        await Assert.That(native.References).IsEqualTo(1);
    }

    /// <summary>Copies a native object.</summary>
    /// <param name="native">The object, or zero.</param>
    /// <returns>The row.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static unsafe WmiRow Detach(IntPtr native) => WmiObject.DetachAndRelease((IWbemClassObject*)native);

    /// <summary>Writes the brightness method parameters.</summary>
    /// <param name="native">The stub.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static unsafe void Fill(WbemObjectStub native) =>
        WmiObject.Fill((IWbemClassObject*)native.Pointer, new Dictionary<string, object> { ["Timeout"] = 0U, ["Brightness"] = byte.MaxValue });

    /// <summary>Creates a reader that owns a stub enumerator.</summary>
    /// <param name="rows">The stub.</param>
    /// <returns>The reader.</returns>
    private static unsafe WmiReader CreateReader(WbemRowsStub rows) => new((IEnumWbemClassObject*)rows.Pointer);

    /// <summary>Applies a security status to a stub.</summary>
    /// <param name="native">The stub.</param>
    /// <param name="status">The security status.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static unsafe void ReleaseUnlessSecured(WbemObjectStub native, int status) =>
        WmiProxy.ReleaseUnlessSecured((IUnknown*)native.Pointer, new(status));

    /// <summary>Secures a stub.</summary>
    /// <param name="native">The stub.</param>
    /// <returns><see langword="true"/> after the call.</returns>
    private static unsafe bool Secure(WbemObjectStub native)
    {
        WmiProxy.Secure((IUnknown*)native.Pointer);
        return true;
    }
}
