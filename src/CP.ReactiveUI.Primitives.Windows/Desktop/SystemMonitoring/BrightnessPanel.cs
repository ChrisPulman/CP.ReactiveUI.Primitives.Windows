// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring;
#endif

/// <summary>An explicitly selected WMI internal panel brightness control.</summary>
[System.Diagnostics.DebuggerDisplay("BrightnessPanel: {_instanceName}")]
public sealed class BrightnessPanel
{
    /// <summary>The maximum brightness percentage.</summary>
    internal const byte MaximumPercentage = 100;

    /// <summary>The namespace of the display driver provider.</summary>
    internal const string PanelNamespace = @"root\wmi";

    /// <summary>The provider class that sets brightness.</summary>
    private const string MethodsClass = "WmiMonitorBrightnessMethods";

    /// <summary>The bounded timeout of each WMI request.</summary>
    private const int RequestTimeoutSeconds = 5;

    /// <summary>The longest time to wait for each WMI request.</summary>
    private static readonly TimeSpan RequestTimeout = TimeSpan.FromSeconds(RequestTimeoutSeconds);

    /// <summary>The display instance identifier.</summary>
    private readonly string _instanceName;

    /// <summary>Opens the provider namespace.</summary>
    private readonly Func<string, IWmiConnection> _connect;

    /// <summary>Initializes a new instance of the <see cref="BrightnessPanel"/> class.</summary>
    /// <param name="instanceName">The display instance identifier.</param>
    /// <param name="connect">Opens the provider namespace.</param>
    private BrightnessPanel(string instanceName, Func<string, IWmiConnection> connect)
    {
        _instanceName = instanceName;
        _connect = connect;
    }

    /// <summary>Selects the exact WMI instance identifier returned by brightness monitoring.</summary>
    /// <param name="instanceName">The WMI display instance identifier.</param>
    /// <returns>The panel target.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static BrightnessPanel ForDisplay(string instanceName) => ForDisplay(instanceName, WmiConnection.Open);

    /// <summary>Immediately requests the panel brightness percentage.</summary>
    /// <param name="percentage">A percentage from 0 through 100.</param>
    /// <returns>This panel.</returns>
    /// <exception cref="ArgumentOutOfRangeException">The percentage is greater than 100.</exception>
    /// <exception cref="InvalidOperationException">The panel is unavailable, or its driver has no WMI brightness control.</exception>
    /// <exception cref="UnauthorizedAccessException">The caller cannot control the panel.</exception>
    /// <exception cref="WindowsManagementException">The display driver rejected the request.</exception>
    public BrightnessPanel SetBrightness(byte percentage)
    {
        ValidatePercentage(percentage);
        PowerNativeMethods.Check(SetProviderBrightness(_instanceName, percentage, _connect));
        return this;
    }

    /// <summary>Selects a panel whose requests use a supplied connection.</summary>
    /// <param name="instanceName">The WMI display instance identifier.</param>
    /// <param name="connect">Opens the provider namespace.</param>
    /// <returns>The panel target.</returns>
    internal static BrightnessPanel ForDisplay(string instanceName, Func<string, IWmiConnection> connect)
    {
        Throw.IfNullOrWhiteSpace(instanceName);
        return new(instanceName, connect);
    }

    /// <summary>Sets brightness on the panel that matches an instance identifier.</summary>
    /// <param name="instanceName">The display instance identifier, compared without case.</param>
    /// <param name="percentage">The valid percentage.</param>
    /// <param name="connect">Opens the provider namespace.</param>
    /// <returns>The native status. Most drivers return none, which means success.</returns>
    internal static uint SetProviderBrightness(string instanceName, byte percentage, Func<string, IWmiConnection> connect)
    {
        var panels = WindowsManagement.Query(PanelNamespace, $"SELECT InstanceName FROM {MethodsClass}", RequestTimeout, connect);
        var target = FindPanel(panels, instanceName);
        return ComApartment.Run(() =>
        {
            using var connection = connect(PanelNamespace);
            return connection.InvokeMethod(
                WmiProjection.ObjectPath(MethodsClass, "InstanceName", target),
                "WmiSetBrightness",
                new Dictionary<string, object> { [nameof(Timeout)] = 0U, ["Brightness"] = percentage },
                RequestTimeout).UInt32("ReturnValue") ?? 0U;
        });
    }

    /// <summary>Rejects percentages above the maximum.</summary>
    /// <param name="percentage">The percentage value.</param>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when <c>percentage &gt; MaximumPercentage</c>.</exception>
    internal static void ValidatePercentage(byte percentage)
    {
#if NETFRAMEWORK
        if (percentage > MaximumPercentage)
        {
            throw new ArgumentOutOfRangeException(nameof(percentage));
        }
#else
        ArgumentOutOfRangeException.ThrowIfGreaterThan(percentage, MaximumPercentage);
#endif
    }

    /// <summary>Finds the provider's spelling of a panel identifier.</summary>
    /// <param name="panels">The controllable panels.</param>
    /// <param name="instanceName">The requested identifier.</param>
    /// <returns>The provider identifier.</returns>
    /// <exception cref="UnauthorizedAccessException">The caller cannot read the provider.</exception>
    /// <exception cref="InvalidOperationException">The provider or the panel is unavailable.</exception>
    private static string FindPanel(WmiQueryResult panels, string instanceName)
    {
        foreach (var panel in panels.Rows)
        {
            if (panel.String("InstanceName") is { } name && string.Equals(name, instanceName, StringComparison.OrdinalIgnoreCase))
            {
                return name;
            }
        }

        const string message = "The selected panel does not expose WMI brightness control.";
        throw panels.Status == WmiQueryStatus.AccessDenied
            ? new UnauthorizedAccessException(panels.Error)
            : new InvalidOperationException(panels.Error is null ? message : $"{message} {panels.Error}");
    }
}
