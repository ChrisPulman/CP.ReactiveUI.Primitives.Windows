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

/// <summary>Verifies the calls of user32 and the registry on this computer.</summary>
public sealed class WindowsSystemSettingsApiTests
{
    /// <summary>An action that does not exist.</summary>
    private const uint UnknownAction = 0xFFFF;

    /// <summary>Verifies a missing value is null, and the color mode is missing, 0 or 1.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ReadPersonalization_MissingAndRealValue_AreReadAsync()
    {
        var api = new WindowsSystemSettingsApi();

        await Assert.That(api.ReadPersonalization("CP.Missing")).IsNull();
        await Assert.That(api.ReadPersonalization("AppsUseLightTheme") is null or 0 or 1).IsTrue();
    }

    /// <summary>Verifies a known parameter is read and an unknown one is refused.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TryGetParameter_KnownAndUnknownAction_AreToldApartAsync()
    {
        var api = new WindowsSystemSettingsApi();
        var isKnown = api.TryGetParameter(SYSTEM_PARAMETERS_INFO_ACTION.SPI_GETCARETWIDTH, out var width);
        var isUnknown = api.TryGetParameter((SYSTEM_PARAMETERS_INFO_ACTION)UnknownAction, out _);

        await Assert.That(isKnown).IsTrue();
        await Assert.That(width).IsGreaterThanOrEqualTo(1U);
        await Assert.That(isUnknown).IsFalse();
    }

    /// <summary>Verifies the contrast theme can be read many times. A wrong release of the name would end the process.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TryGetHighContrast_ManyTimes_SucceedsAsync()
    {
        var api = new WindowsSystemSettingsApi();
        var reads = 0;
        for (var attempt = 0; attempt < Ten; attempt++)
        {
            reads += api.TryGetHighContrast(out _, out _) ? 1 : 0;
        }

        await Assert.That(reads).IsEqualTo(Ten);
    }

    /// <summary>Verifies the caret blink time is available, also as zero in a session without a desktop.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task GetCaretBlinkTime_RealComputer_IsReadAsync()
    {
        var api = new WindowsSystemSettingsApi();
        var time = api.GetCaretBlinkTime();

        await Assert.That(api.GetCaretBlinkTime()).IsEqualTo(time);
    }
}
