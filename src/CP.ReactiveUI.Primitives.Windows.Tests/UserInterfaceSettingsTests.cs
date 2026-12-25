// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using TUnit.Assertions.Enums;
#if REACTIVE_TEST_SHIM
using CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Appearance;
#else
using CP.ReactiveUI.Primitives.Windows.Desktop.Appearance;
#endif

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Verifies the colors and the text size that a Windows Runtime class provides.</summary>
public sealed class UserInterfaceSettingsTests
{
    /// <summary>The HRESULT on a thread that belongs to a single-threaded apartment.</summary>
    private const int ChangedMode = unchecked((int)0x80010106);

    /// <summary>The text size of the fake object.</summary>
    private const double EnlargedText = 1.5;

    /// <summary>The first call of each read.</summary>
    private const string Initialize = "Initialize";

    /// <summary>The call that creates the object.</summary>
    private const string Activate = "Activate";

    /// <summary>The call that releases the object.</summary>
    private const string Release = "Release 4321";

    /// <summary>The call that balances the first one.</summary>
    private const string Uninitialize = "Uninitialize";

    /// <summary>The interface with the colors.</summary>
    private static readonly Guid ColorInterface = new("03021BE4-5254-4781-8194-5168F7D06D7B");

    /// <summary>The interface with the text size.</summary>
    private static readonly Guid TextScaleInterface = new("BAD82401-2721-44F9-BB91-2BB228BE442F");

    /// <summary>Verifies each color goes to its own property, and the object and the apartment are released.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ReadAccent_AllColors_AreAssignedAsync()
    {
        var api = new FakeUserInterfaceSettingsApi();
        AccentPalette expected = new(
            CreateColor(Five),
            CreateColor(Six),
            CreateColor(Seven),
            CreateColor(Eight),
            CreateColor(Four),
            CreateColor(Three),
            CreateColor(Two));

        await Assert.That(UserInterfaceSettings.ReadAccent(api)).IsEqualTo(expected);
        await Assert.That(api.Activations).IsEquivalentTo([("Windows.UI.ViewManagement.UISettings", ColorInterface)]);
        await Assert.That(api.Calls).IsEquivalentTo([Initialize, Activate, Release, Uninitialize], CollectionOrdering.Matching);

        static Color CreateColor(int red) => Color.FromArgb(byte.MaxValue, red, 0, 1);
    }

    /// <summary>Verifies one missing color gives no palette, so that a palette never mixes two sources.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ReadAccent_MissingColor_IsNullAsync()
    {
        var api = new FakeUserInterfaceSettingsApi { MissingColor = UserInterfaceColorType.AccentDark1 };

        await Assert.That(UserInterfaceSettings.ReadAccent(api)).IsNull();
        await Assert.That(api.Calls).IsEquivalentTo([Initialize, Activate, Release, Uninitialize], CollectionOrdering.Matching);
    }

    /// <summary>Verifies the initialization is balanced only when Windows counted it.</summary>
    /// <param name="result">The result of the initialization.</param>
    /// <param name="isBalanced">Whether the initialization must be balanced.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(0, true)]
    [Arguments(1, true)]
    [Arguments(ChangedMode, false)]
    public async Task ReadTextScaleFactor_Initialization_IsBalancedAsync(int result, bool isBalanced)
    {
        var api = new FakeUserInterfaceSettingsApi { InitializeResult = result, TextScaleFactor = EnlargedText };

        await Assert.That(UserInterfaceSettings.ReadTextScaleFactor(api)).IsEqualTo(EnlargedText);
        await Assert.That(api.Activations[0].InterfaceId).IsEqualTo(TextScaleInterface);
        await Assert.That(api.Calls.Contains(Uninitialize)).IsEqualTo(isBalanced);
        await Assert.That(api.Calls.Contains(Release)).IsTrue();
    }

    /// <summary>Verifies the defaults when Windows cannot create the object or read the value.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Read_Failures_GiveDefaultsAsync()
    {
        var missing = new FakeUserInterfaceSettingsApi { ActivateResult = FakeUserInterfaceSettingsApi.Failure };
        var broken = new FakeUserInterfaceSettingsApi { TextScaleResult = FakeUserInterfaceSettingsApi.Failure };

        await Assert.That(UserInterfaceSettings.ReadAccent(missing)).IsNull();
        await Assert.That(UserInterfaceSettings.ReadTextScaleFactor(missing)).IsEqualTo(One);
        await Assert.That(UserInterfaceSettings.ReadTextScaleFactor(broken)).IsEqualTo(One);
        await Assert.That(missing.Calls).IsEquivalentTo([Initialize, Activate, Uninitialize, Initialize, Activate, Uninitialize], CollectionOrdering.Matching);
        await Assert.That(broken.Calls).IsEquivalentTo([Initialize, Activate, Release, Uninitialize], CollectionOrdering.Matching);
    }

    /// <summary>Verifies a Windows version without the class is not asked.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Read_OldWindows_CallsNothingAsync()
    {
        var api = new FakeUserInterfaceSettingsApi { TextScaleFactor = EnlargedText };
        using var version = WindowsVersion.OverrideVersionProviderForTesting(static () => new(Six, One));

        await Assert.That(UserInterfaceSettings.ReadAccent(api)).IsNull();
        await Assert.That(UserInterfaceSettings.ReadTextScaleFactor(api)).IsEqualTo(One);
        await Assert.That(api.Calls).IsEmpty();
    }
}
