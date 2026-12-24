// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using Windows.Win32.System.Wmi;

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring;
#endif

/// <summary>Reads rows from a WMI enumerator one at a time.</summary>
internal sealed unsafe class WmiReader : IWmiReader
{
    /// <summary>The owned enumerator proxy.</summary>
    private IEnumWbemClassObject* _rows;

    /// <summary>Initializes a new instance of the <see cref="WmiReader"/> class.</summary>
    /// <param name="rows">The enumerator proxy to own.</param>
    internal WmiReader(IEnumWbemClassObject* rows) => _rows = rows;

    /// <summary>Cancels the query and releases its enumerator.</summary>
    public void Dispose()
    {
        if (_rows is null)
        {
            return;
        }

        _ = _rows->Release();
        _rows = null;
    }

    /// <inheritdoc />
    public WmiRead Read(TimeSpan timeout)
    {
        IWbemClassObject* row = null;
        var status = WmiError.Check(_rows->Next(ToMilliseconds(timeout), 1, &row, out var count));
        if (count != 0)
        {
            return new(WmiReadStatus.Row, WmiObject.DetachAndRelease(row));
        }

        return new(status.Value == (int)WBEMSTATUS.WBEM_S_TIMEDOUT ? WmiReadStatus.TimedOut : WmiReadStatus.Completed);
    }

    /// <summary>Converts a wait to whole milliseconds, rounding up so that a short wait never becomes a poll.</summary>
    /// <param name="timeout">The wait.</param>
    /// <returns>The native wait.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static int ToMilliseconds(TimeSpan timeout) => checked((int)Math.Ceiling(timeout.TotalMilliseconds));
}
