// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Power;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Power;
#endif

/// <summary>An owned snapshot of one power-setting notification. Unrelated values are null.</summary>
[DebuggerDisplay("{Setting}: {Value}")]
public sealed class PowerSettingChange
{
    /// <summary>The highest valid battery charge percentage.</summary>
    private const uint MaximumPercentage = 100;

    /// <summary>Initializes a new instance of the <see cref="PowerSettingChange"/> class.</summary>
    /// <param name="setting">The setting identifier.</param>
    /// <param name="value">The native DWORD value.</param>
    internal PowerSettingChange(Guid setting, uint value)
    {
        Setting = setting;
        Value = value;
    }

    /// <summary>Gets the native setting identifier.</summary>
    public Guid Setting { get; }

    /// <summary>Gets the copied native value, including unrecognized future values.</summary>
    public uint Value { get; }

    /// <summary>Gets the reported power source, or null for another setting or an unknown value.</summary>
    public PowerSource? Source => Setting == PowerSettingListener.PowerSourceSetting && Value <= (uint)PowerSource.ShortTerm ? (PowerSource)Value : null;

    /// <summary>Gets the battery percentage, or null for another setting or an unknown value.</summary>
    public byte? BatteryPercentage => Setting == PowerSettingListener.BatteryPercentageSetting && Value <= MaximumPercentage ? (byte)Value : null;

    /// <summary>Gets whether battery saver is enabled, or null for another setting or an unknown value.</summary>
    public bool? IsBatterySaverEnabled => Setting == PowerSettingListener.BatterySaverSetting && Value <= 1 ? Value == 1 : null;
}
