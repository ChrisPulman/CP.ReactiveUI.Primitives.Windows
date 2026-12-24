// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Structs;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Input.Structs;
#endif
/// <summary>
///     Describes the format of the raw input from a Human Interface Device (HID).
///     See <a href="https://msdn.microsoft.com/en-us/library/windows/desktop/ms645549.aspx">RAWHID structure</a>
/// </summary>
/// <remarks>The structure holds the first 16 bytes of the raw data. <see cref="RawInputEventArgs.HidData" /> holds all of it.</remarks>
[System.Diagnostics.DebuggerDisplay("RawHID: {ReportSize} x {ReportCount}")]
[StructLayout(LayoutKind.Sequential)]
public readonly record struct RawHID
{
    /// <summary>The number of raw data bytes held by this structure.</summary>
    private const int InlineDataSize = 16;

    /// <summary>The size, in bytes, of each HID input in the raw data buffer.</summary>
    private readonly uint _inputSize;

    /// <summary>The number of HID inputs in the raw data buffer.</summary>
    private readonly uint _inputCount;

    /// <summary>The first four bytes of the raw input data.</summary>
    private readonly uint _data0;

    /// <summary>The second four bytes of the raw input data.</summary>
    private readonly uint _data1;

    /// <summary>The third four bytes of the raw input data.</summary>
    private readonly uint _data2;

    /// <summary>The last four bytes of the raw input data that this structure holds.</summary>
    private readonly uint _data3;

    /// <summary>Gets the size, in bytes, of each HID input report.</summary>
    public uint ReportSize => _inputSize;

    /// <summary>Gets the number of HID input reports.</summary>
    public uint ReportCount => _inputCount;

    /// <summary>Returns the raw input data held by this structure, as an array of bytes.</summary>
    /// <returns>The first bytes of the raw input data, at most 16.</returns>
    public byte[] GetData()
    {
        var inline = new[] { _data0, _data1, _data2, _data3 };
        var data = new byte[(int)Math.Min((ulong)_inputSize * _inputCount, InlineDataSize)];
        Buffer.BlockCopy(inline, 0, data, 0, data.Length);
        return data;
    }
}
