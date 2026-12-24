// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CP.ReactiveUI.Primitives.Windows.Integrations.Citrix;
using CP.ReactiveUI.Primitives.Windows.Integrations.Citrix.Enums;

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Answers one information class with fixed data, and rejects all others.</summary>
internal sealed class FakeWinFrameApi : IWinFrameApi, IDisposable
{
    /// <summary>The information class that is answered.</summary>
    private readonly InfoClasses _infoClass;

    /// <summary>The answer.</summary>
    private readonly byte[] _data;

    /// <summary>The replaced native functions.</summary>
    private readonly IWinFrameApi _previous;

    /// <summary>Initializes a new instance of the <see cref="FakeWinFrameApi" /> class.</summary>
    /// <param name="infoClass">The information class that is answered.</param>
    /// <param name="data">The answer, or <see langword="null" /> for an answer without a buffer.</param>
    internal FakeWinFrameApi(InfoClasses infoClass, byte[] data)
    {
        _infoClass = infoClass;
        _data = data;
        _previous = WinFrame.ExchangeApi(this);
    }

    /// <summary>Gets the error code of a wait that fails, or zero for a wait that succeeds.</summary>
    internal int WaitError { get; init; }

    /// <summary>Gets the reported number of bytes, or <see langword="null" /> for the length of the answer.</summary>
    internal int? ReportedLength { get; init; }

    /// <summary>Gets the last requested event mask.</summary>
    internal EventMask LastMask { get; private set; }

    /// <summary>Gets the number of released answers.</summary>
    internal int FreeCount { get; private set; }

    /// <inheritdoc />
    public bool QuerySessionInformation(IntPtr serverHandle, int sessionId, InfoClasses infoType, out IntPtr buffer, out int bytesReturned)
    {
        buffer = IntPtr.Zero;
        bytesReturned = 0;
        if (infoType != _infoClass)
        {
            return false;
        }

        if (_data is null)
        {
            return true;
        }

        buffer = Marshal.AllocHGlobal(_data.Length);
        Marshal.Copy(_data, 0, buffer, _data.Length);
        bytesReturned = ReportedLength ?? _data.Length;
        return true;
    }

    /// <inheritdoc />
    public bool WaitSystemEvent(IntPtr serverHandle, EventMask eventMask, out EventMask eventFlags)
    {
        LastMask = eventMask;
        eventFlags = EventMask.None;
#if !NETFRAMEWORK
        Marshal.SetLastPInvokeError(WaitError);
#endif
        return WaitError == 0;
    }

    /// <inheritdoc />
    public void FreeMemory(IntPtr memory)
    {
        FreeCount++;
        Marshal.FreeHGlobal(memory);
    }

    /// <inheritdoc />
    public void Dispose() => _ = WinFrame.ExchangeApi(_previous);
}
