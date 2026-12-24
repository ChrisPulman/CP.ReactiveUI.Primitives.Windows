// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
#if REACTIVE_TEST_SHIM
using CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring;
#else
using CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring;
#endif

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Verifies brightness argument validation without controlling a display.</summary>
public sealed class BrightnessPanelTests
{
    /// <summary>The fixture panel identifier.</summary>
    private const string PanelName = "panel";

    /// <summary>The provider property that identifies a panel.</summary>
    private const string InstanceNameProperty = "InstanceName";

    /// <summary>The provider property that marks an active panel.</summary>
    private const string ActiveProperty = "Active";

    /// <summary>Invalid percentages fail before a WMI request.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task SetBrightness_InvalidPercentage_Throws() =>
        await Assert.That(static () => BrightnessPanel.ForDisplay("mock").SetBrightness(byte.MaxValue)).Throws<ArgumentOutOfRangeException>();

    /// <summary>Percentage boundaries are accepted by the pure validation seam.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task ValidatePercentage_Boundaries_Accepts()
    {
        await Assert.That(static () => BrightnessPanel.ValidatePercentage(0)).ThrowsNothing();
        await Assert.That(static () => BrightnessPanel.ValidatePercentage(BrightnessPanel.MaximumPercentage)).ThrowsNothing();
    }

    /// <summary>An empty WMI instance identifier is rejected.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task ForDisplay_EmptyIdentifier_Throws() =>
        await Assert.That(static () => BrightnessPanel.ForDisplay(string.Empty)).Throws<ArgumentException>();

    /// <summary>An empty logical monitor handle is rejected before native enumeration.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task OpenForMonitor_EmptyHandle_Throws() =>
        await Assert.That(static () => BrightnessDisplay.OpenForMonitor(IntPtr.Zero)).Throws<ArgumentException>();

    /// <summary>An accepted request reaches the selected panel and returns it.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task SetBrightness_AcceptedRequest_ReturnsPanelAsync()
    {
        const byte percentage = 30;
        var connection = new FakeWmiConnection(CreatePanel(PanelName));
        var panel = BrightnessPanel.ForDisplay(PanelName, _ => connection);

        await Assert.That(panel.SetBrightness(percentage)).IsSameReferenceAs(panel);
        await Assert.That(connection.Arguments!["Brightness"]).IsEqualTo(percentage);
    }

    /// <summary>A status that the driver returns becomes a native error.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task SetBrightness_RejectedRequest_ThrowsNativeErrorAsync()
    {
        const int denied = 5;
        var connection = new FakeWmiConnection(CreatePanel(PanelName)) { Output = FakeWmiConnection.CreateRow(("ReturnValue", (uint)denied)) };
        var panel = BrightnessPanel.ForDisplay(PanelName, _ => connection);

        var error = await Assert.That(() => panel.SetBrightness(1)).Throws<NativeWin32Exception>();
        await Assert.That(error!.NativeErrorCode).IsEqualTo(denied);
    }

    /// <summary>The panel match ignores case and invokes the provider's own instance path.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task SetProviderBrightness_MatchingPanel_InvokesMethodAsync()
    {
        const byte percentage = 40;
        var opened = new List<string>();
        var connection = new FakeWmiConnection(CreatePanel(null), CreatePanel("OTHER"), CreatePanel(@"DISPLAY\Panel"));
        var status = BrightnessPanel.SetProviderBrightness(@"display\panel", percentage, path =>
        {
            opened.Add(path);
            return connection;
        });

        await Assert.That(status).IsEqualTo(0U);
        await Assert.That(connection.ObjectPath).IsEqualTo("WmiMonitorBrightnessMethods.InstanceName=\"DISPLAY\\\\Panel\"");
        await Assert.That(connection.Method).IsEqualTo("WmiSetBrightness");
        await Assert.That(connection.Arguments!["Timeout"]).IsEqualTo(0U);
        await Assert.That(connection.Arguments["Brightness"]).IsEqualTo(percentage);
        await Assert.That(opened.TrueForAll(static path => path == BrightnessPanel.PanelNamespace)).IsTrue();
        await Assert.That(connection.DisposeCount).IsEqualTo(opened.Count);
    }

    /// <summary>A status from the driver is preserved.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task SetProviderBrightness_DriverStatus_ReturnsStatusAsync()
    {
        const uint denied = 5U;
        var connection = new FakeWmiConnection(CreatePanel(PanelName)) { Output = FakeWmiConnection.CreateRow(("ReturnValue", denied)) };
        await Assert.That(BrightnessPanel.SetProviderBrightness(PanelName, 1, _ => connection)).IsEqualTo(denied);
    }

    /// <summary>A missing panel fails without a provider method.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task SetProviderBrightness_MissingPanel_ThrowsAsync()
    {
        var connection = new FakeWmiConnection(CreatePanel("other"));
        await Assert.That(() => BrightnessPanel.SetProviderBrightness(PanelName, 1, _ => connection)).Throws<InvalidOperationException>();
        await Assert.That(connection.Method).IsNull();
    }

    /// <summary>A provider failure explains why the panel is unavailable.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task SetProviderBrightness_FailedProvider_ExplainsFailureAsync()
    {
        const string reason = "driver unavailable";
        var exception = await Assert.That(static () => BrightnessPanel.SetProviderBrightness(PanelName, 1, static _ => throw new WindowsManagementException(reason)))
            .Throws<InvalidOperationException>();
        await Assert.That(exception!.Message).Contains(reason);
    }

    /// <summary>A denied provider keeps the standard access exception.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task SetProviderBrightness_DeniedProvider_ThrowsAccessExceptionAsync() =>
        await Assert.That(static () => BrightnessPanel.SetProviderBrightness(PanelName, 1, static _ => throw new UnauthorizedAccessException()))
            .Throws<UnauthorizedAccessException>();

    /// <summary>An unknown panel changes no display on the native provider.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task SetBrightness_UnknownPanel_ThrowsAsync() =>
        await Assert.That(static () => BrightnessPanel.ForDisplay("CP_NonexistentPanel").SetBrightness(1)).ThrowsException();

    /// <summary>Only active panels are reported, together with the provider failure.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task AddPanels_PartialQuery_ReportsActivePanelsAndErrorAsync()
    {
        const byte brightness = 60;
        const string error = "partial";
        const int activeCount = 2;
        var samples = new List<BrightnessSample>();
        var errors = new List<string>();
        WmiRow[] rows =
        [
            FakeWmiConnection.CreateRow((InstanceNameProperty, PanelName), ("CurrentBrightness", brightness), (ActiveProperty, true)),
            FakeWmiConnection.CreateRow((InstanceNameProperty, "inactive"), (ActiveProperty, false)),
            FakeWmiConnection.CreateRow((ActiveProperty, true)),
        ];
        BrightnessMonitoring.AddPanels(new(WmiQueryStatus.Failed, rows, error), samples, errors);

        await Assert.That(samples.Count).IsEqualTo(activeCount);
        await Assert.That(samples[0].Id).IsEqualTo(PanelName);
        await Assert.That(samples[0].Current).IsEqualTo((uint)brightness);
        await Assert.That(samples[0].Maximum).IsEqualTo((uint)BrightnessPanel.MaximumPercentage);
        await Assert.That(samples[0].Transport).IsEqualTo(BrightnessTransport.Wmi);
        await Assert.That(samples[1].Id).IsEqualTo(string.Empty);
        await Assert.That(samples[1].Current).IsNull();
        await Assert.That(errors.Count).IsEqualTo(1);
        await Assert.That(errors[0]).IsEqualTo(error);
    }

    /// <summary>A complete query adds no error.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task AddPanels_CompleteQuery_HasNoErrorAsync()
    {
        var samples = new List<BrightnessSample>();
        var errors = new List<string>();
        BrightnessMonitoring.AddPanels(new(WmiQueryStatus.Available, []), samples, errors);
        await Assert.That(samples).IsEmpty();
        await Assert.That(errors).IsEmpty();
    }

    /// <summary>Scripts one panel row.</summary>
    /// <param name="name">The instance identifier.</param>
    /// <returns>The scripted read.</returns>
    private static Func<WmiRead> CreatePanel(string? name) =>
        () => new(WmiReadStatus.Row, FakeWmiConnection.CreateRow((InstanceNameProperty, name)));
}
