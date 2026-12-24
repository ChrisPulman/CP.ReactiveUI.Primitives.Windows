// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
#if REACTIVE_TEST_SHIM
using CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Appearance;
#else
using CP.ReactiveUI.Primitives.Windows.Desktop.Appearance;
#endif

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Verifies the calls of the Windows Runtime on this computer.</summary>
#if NET
[System.Runtime.Versioning.SupportedOSPlatform("windows8.0")]
#endif
public sealed class WindowsUserInterfaceSettingsApiTests
{
    /// <summary>The runtime class name.</summary>
    private const string ClassName = "Windows.UI.ViewManagement.UISettings";

    /// <summary>The HRESULT for an interface that the object does not have.</summary>
    private const int NoInterface = unchecked((int)0x80004002);

    /// <summary>The largest factor that a user can select.</summary>
    private const double MaximumTextScaleFactor = 2.25;

    /// <summary>The interface with the colors.</summary>
    private static readonly Guid ColorInterface = new("03021BE4-5254-4781-8194-5168F7D06D7B");

    /// <summary>The interface with the text size.</summary>
    private static readonly Guid TextScaleInterface = new("BAD82401-2721-44F9-BB91-2BB228BE442F");

    /// <summary>Verifies the accent color is read on the single-threaded thread of this test and on a thread pool thread.</summary>
    /// <param name="isThreadPool">Whether the thread pool runs the calls.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task GetColorValue_EveryApartment_IsReadAsync(bool isThreadPool)
    {
        var (activation, result, color) = isThreadPool ? await Task.Run(ReadColor) : ReadColor();

        await Assert.That(activation).IsEqualTo(0);
        await Assert.That(result).IsEqualTo(0);
        await Assert.That(color.A).IsEqualTo(byte.MaxValue);
    }

    /// <summary>Verifies the text size is read on the single-threaded thread of this test and on a thread pool thread.</summary>
    /// <param name="isThreadPool">Whether the thread pool runs the calls.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task GetTextScaleFactor_EveryApartment_IsReadAsync(bool isThreadPool)
    {
        var (activation, result, factor) = isThreadPool ? await Task.Run(ReadTextScaleFactor) : ReadTextScaleFactor();

        await Assert.That(activation).IsEqualTo(0);
        await Assert.That(result).IsEqualTo(0);
        await Assert.That(factor).IsGreaterThanOrEqualTo(One);
        await Assert.That(factor).IsLessThanOrEqualTo(MaximumTextScaleFactor);
    }

    /// <summary>Verifies an unknown class and an unknown interface are errors without a pointer.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Activate_UnknownNames_ReturnErrorsAsync()
    {
        var api = new WindowsUserInterfaceSettingsApi();

        var unknownClass = Activate(api, "CP.Missing.Class", ColorInterface);
        var unknownInterface = Activate(api, ClassName, new("6F1D0A5B-7B07-4C5C-9E3C-2B2A6C9D1F10"));

        await Assert.That(unknownClass.Result).IsLessThan(0);
        await Assert.That(unknownClass.Instance).IsEqualTo(IntPtr.Zero);
        await Assert.That(unknownInterface).IsEqualTo((NoInterface, IntPtr.Zero));
    }

    /// <summary>Creates an object that does not exist, so nothing must be released.</summary>
    /// <param name="api">The native functions.</param>
    /// <param name="className">The runtime class name.</param>
    /// <param name="interfaceId">The interface to return.</param>
    /// <returns>The HRESULT and the pointer.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static (int Result, IntPtr Instance) Activate(WindowsUserInterfaceSettingsApi api, string className, Guid interfaceId) =>
        RunInitialized(api, () => (api.Activate(className, interfaceId, out var instance), instance));

    /// <summary>Reads the accent color on the current thread.</summary>
    /// <returns>The HRESULTs of the activation and of the read, and the color.</returns>
    private static (int Activation, int Result, UserInterfaceColor Color) ReadColor()
    {
        var api = new WindowsUserInterfaceSettingsApi();
        return RunInitialized(api, () =>
        {
            var activation = api.Activate(ClassName, ColorInterface, out var settings);
            var result = api.GetColorValue(settings, UserInterfaceColorType.Accent, out var color);
            api.Release(settings);
            return (activation, result, color);
        });
    }

    /// <summary>Reads the text size on the current thread.</summary>
    /// <returns>The HRESULTs of the activation and of the read, and the factor.</returns>
    private static (int Activation, int Result, double Factor) ReadTextScaleFactor()
    {
        var api = new WindowsUserInterfaceSettingsApi();
        return RunInitialized(api, () =>
        {
            var activation = api.Activate(ClassName, TextScaleInterface, out var settings);
            var result = api.GetTextScaleFactor(settings, out var factor);
            api.Release(settings);
            return (activation, result, factor);
        });
    }

    /// <summary>Runs a call in an initialized apartment, as the library does.</summary>
    /// <typeparam name="T">The result type.</typeparam>
    /// <param name="api">The native functions.</param>
    /// <param name="call">The call.</param>
    /// <returns>The result of the call.</returns>
    private static T RunInitialized<T>(WindowsUserInterfaceSettingsApi api, Func<T> call)
    {
        var initialization = api.Initialize();
        try
        {
            return call();
        }
        finally
        {
            if (initialization >= 0)
            {
                api.Uninitialize();
            }
        }
    }
}
