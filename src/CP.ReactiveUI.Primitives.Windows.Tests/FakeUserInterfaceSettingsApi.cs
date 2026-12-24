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

/// <summary>Replaces the Windows Runtime class with the colors and the text size.</summary>
internal sealed class FakeUserInterfaceSettingsApi : IUserInterfaceSettingsApi
{
    /// <summary>The HRESULT for a failure that has no special meaning.</summary>
    internal const int Failure = unchecked((int)0x80004005);

    /// <summary>The pointer of the fake object.</summary>
    private const int Instance = 0x4321;

    /// <summary>Gets or sets the result of the initialization.</summary>
    internal int InitializeResult { get; set; }

    /// <summary>Gets or sets the result of the activation.</summary>
    internal int ActivateResult { get; set; }

    /// <summary>Gets or sets the color that cannot be read.</summary>
    internal UserInterfaceColorType? MissingColor { get; set; }

    /// <summary>Gets or sets the result of the text size.</summary>
    internal int TextScaleResult { get; set; }

    /// <summary>Gets or sets the text size.</summary>
    internal double TextScaleFactor { get; set; }

    /// <summary>Gets the calls in their order.</summary>
    internal List<string> Calls { get; } = [];

    /// <summary>Gets the class and the interface of each activation.</summary>
    internal List<(string ClassName, Guid InterfaceId)> Activations { get; } = [];

    /// <inheritdoc />
    public int Initialize()
    {
        Calls.Add(nameof(Initialize));
        return InitializeResult;
    }

    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Uninitialize() => Calls.Add(nameof(Uninitialize));

    /// <inheritdoc />
    public int Activate(string className, Guid interfaceId, out IntPtr instance)
    {
        Calls.Add(nameof(Activate));
        Activations.Add((className, interfaceId));
        instance = ActivateResult < 0 ? IntPtr.Zero : new(Instance);
        return ActivateResult;
    }

    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Release(IntPtr instance) => Calls.Add($"{nameof(Release)} {(int)instance:X}");

    /// <inheritdoc />
    public int GetColorValue(IntPtr settings, UserInterfaceColorType colorType, out UserInterfaceColor color)
    {
        color = new(byte.MaxValue, (byte)colorType, 0, 1);
        return colorType == MissingColor ? Failure : 0;
    }

    /// <inheritdoc />
    public int GetTextScaleFactor(IntPtr settings, out double factor)
    {
        factor = TextScaleFactor;
        return TextScaleResult;
    }
}
