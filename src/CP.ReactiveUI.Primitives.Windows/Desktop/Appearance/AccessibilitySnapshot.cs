// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Appearance;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Appearance;
#endif

/// <summary>Describes the accessibility settings that an app should follow when it draws, animates and shows messages.</summary>
[System.Diagnostics.DebuggerDisplay("Animations: {AreAnimationsEnabled}, contrast theme: {HighContrastScheme}, text: {TextScaleFactor}")]
public sealed record AccessibilitySnapshot
{
    /// <summary>Gets a value indicating whether animations inside windows are allowed.</summary>
    public bool AreAnimationsEnabled { get; init; }

    /// <summary>Gets a value indicating whether a contrast theme is active.</summary>
    public bool IsHighContrast { get; init; }

    /// <summary>Gets the name of the active contrast theme, or <see langword="null" /> when none is active.</summary>
    public string? HighContrastScheme { get; init; }

    /// <summary>Gets a value indicating whether a screen reader announced itself to Windows. Narrator does not.</summary>
    public bool IsScreenReaderPresent { get; init; }

    /// <summary>Gets a value indicating whether access keys are always underlined.</summary>
    public bool AreAccessKeysUnderlined { get; init; }

    /// <summary>Gets a value indicating whether the user prefers the keyboard to the mouse.</summary>
    public bool IsKeyboardPreferred { get; init; }

    /// <summary>Gets the factor from 1 to 2.25 by which the user enlarges text. It does not include the display scale.</summary>
    public double TextScaleFactor { get; init; }

    /// <summary>Gets the width in pixels of the left and right edges of the focus rectangle.</summary>
    public int FocusBorderWidth { get; init; }

    /// <summary>Gets the height in pixels of the top and bottom edges of the focus rectangle.</summary>
    public int FocusBorderHeight { get; init; }

    /// <summary>Gets the width of the caret in pixels.</summary>
    public int CaretWidth { get; init; }

    /// <summary>Gets the time between two changes of the caret, or <see langword="null" /> when the caret does not blink.</summary>
    public TimeSpan? CaretBlinkInterval { get; init; }

    /// <summary>Gets the time for which a message that disappears by itself should stay.</summary>
    public TimeSpan MessageDuration { get; init; }
}
