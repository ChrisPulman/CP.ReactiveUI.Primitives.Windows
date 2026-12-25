// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using Microsoft.Win32;
using Windows.Win32;
using Windows.Win32.UI.Accessibility;
using Windows.Win32.UI.WindowsAndMessaging;

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Appearance;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Appearance;
#endif

/// <summary>Calls user32 and reads the registry.</summary>
internal sealed unsafe class WindowsSystemSettingsApi : ISystemSettingsApi
{
    /// <summary>The key with the color modes and the transparency setting.</summary>
    private const string PersonalizationKey = @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize";

    /// <inheritdoc />
    public int? ReadPersonalization(string valueName)
    {
        using var key = Registry.CurrentUser.OpenSubKey(PersonalizationKey);
        return RegistryValueReader.GetValue(key, valueName) as int?;
    }

    /// <inheritdoc />
    public bool TryGetParameter(SYSTEM_PARAMETERS_INFO_ACTION action, out uint value)
    {
        fixed (uint* pointer = &value)
        {
            return PInvoke.SystemParametersInfo(action, 0, pointer, 0);
        }
    }

    /// <inheritdoc />
    public bool TryGetHighContrast(out uint flags, out string? scheme)
    {
        var size = checked((uint)sizeof(HIGHCONTRASTW));
        HIGHCONTRASTW highContrast = new() { cbSize = size };
        var result = PInvoke.SystemParametersInfo(SYSTEM_PARAMETERS_INFO_ACTION.SPI_GETHIGHCONTRAST, size, &highContrast, 0);
        flags = (uint)highContrast.dwFlags;

        // Windows keeps this text and returns the same address each time. The documentation of HIGHCONTRAST asks for LocalFree, but that damages the heap.
        scheme = highContrast.lpszDefaultScheme.ToString();
        return result;
    }

    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public uint GetCaretBlinkTime() => PInvoke.GetCaretBlinkTime();
}
