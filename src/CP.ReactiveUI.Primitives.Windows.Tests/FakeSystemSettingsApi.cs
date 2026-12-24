// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using Windows.Win32.UI.WindowsAndMessaging;
#if REACTIVE_TEST_SHIM
using CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Appearance;
#else
using CP.ReactiveUI.Primitives.Windows.Desktop.Appearance;
#endif

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Replaces the settings of the computer.</summary>
internal sealed class FakeSystemSettingsApi : ISystemSettingsApi
{
    /// <summary>Gets the numbers in the registry key of the personalization settings.</summary>
    internal Dictionary<string, int> Personalization { get; } = [];

    /// <summary>Gets the system parameters that Windows supports.</summary>
    internal Dictionary<SYSTEM_PARAMETERS_INFO_ACTION, uint> Parameters { get; } = [];

    /// <summary>Gets or sets a value indicating whether the contrast theme can be read.</summary>
    internal bool HasHighContrast { get; set; } = true;

    /// <summary>Gets or sets the HCF flags.</summary>
    internal uint HighContrastFlags { get; set; }

    /// <summary>Gets or sets the name of the contrast theme.</summary>
    internal string? HighContrastScheme { get; set; }

    /// <summary>Gets or sets the native caret blink time.</summary>
    internal uint CaretBlinkTime { get; set; }

    /// <inheritdoc />
    public int? ReadPersonalization(string valueName) => Personalization.TryGetValue(valueName, out var value) ? value : null;

    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool TryGetParameter(SYSTEM_PARAMETERS_INFO_ACTION action, out uint value) => Parameters.TryGetValue(action, out value);

    /// <inheritdoc />
    public bool TryGetHighContrast(out uint flags, out string? scheme)
    {
        flags = HighContrastFlags;
        scheme = HighContrastScheme;
        return HasHighContrast;
    }

    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public uint GetCaretBlinkTime() => CaretBlinkTime;
}
