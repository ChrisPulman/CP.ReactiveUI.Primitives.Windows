// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Input;
#endif
/// <summary>Raw Input information.</summary>
[System.Diagnostics.DebuggerDisplay("RawInputEventArgs: {IsForeground}")]
public class RawInputEventArgs : EventArgs
{
    /// <summary>Gets or sets if true the application was in the foreground.</summary>
    public bool IsForeground { get; set; }

    /// <summary>Gets or sets the actual raw input.</summary>
    public RawInput RawInput { get; set; }

    /// <summary>
    /// Gets or sets the bytes of all reports from a Human Interface Device (HID), which is empty for a mouse or keyboard.
    /// The reports follow each other. <see cref="RawHID.ReportSize" /> and <see cref="RawHID.ReportCount" /> describe them.
    /// </summary>
    public ReadOnlyMemory<byte> HidData { get; set; }
}
