// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using Windows.Win32.UI.WindowsAndMessaging;

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Appearance;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Appearance;
#endif

/// <summary>Reads settings from user32 and from the registry of the current user.</summary>
internal interface ISystemSettingsApi
{
    /// <summary>Reads a number of the personalization settings of the current user.</summary>
    /// <param name="valueName">The registry value name.</param>
    /// <returns>The number, or <see langword="null" /> when the value does not exist.</returns>
    int? ReadPersonalization(string valueName);

    /// <summary>Reads a system parameter that fills one 32-bit number.</summary>
    /// <param name="action">The parameter to read.</param>
    /// <param name="value">The number.</param>
    /// <returns><see langword="true" /> when Windows supports the parameter.</returns>
    bool TryGetParameter(SYSTEM_PARAMETERS_INFO_ACTION action, out uint value);

    /// <summary>Reads the contrast theme setting.</summary>
    /// <param name="flags">The HCF flags.</param>
    /// <param name="scheme">The name of the contrast theme.</param>
    /// <returns><see langword="true" /> when the setting was read.</returns>
    bool TryGetHighContrast(out uint flags, out string? scheme);

    /// <summary>Gets the time between two changes of the caret.</summary>
    /// <returns>The time in milliseconds, zero after a failure, or the largest number when the caret does not blink.</returns>
    uint GetCaretBlinkTime();
}
