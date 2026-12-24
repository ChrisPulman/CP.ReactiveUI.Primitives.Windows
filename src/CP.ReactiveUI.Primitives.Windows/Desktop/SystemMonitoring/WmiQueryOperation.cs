// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring;
#endif

/// <summary>Runs one WMI query within a time budget and reports failures as query availability.</summary>
internal static class WmiQueryOperation
{
    /// <summary>Reads a query until it completes, fails, or exhausts its budget.</summary>
    /// <param name="connect">Opens the provider namespace.</param>
    /// <param name="wql">The SELECT query.</param>
    /// <param name="timeout">The budget for the rows, which starts once the namespace is open.</param>
    /// <returns>The availability and every row read before the query ended.</returns>
    internal static WmiQueryResult Execute(Func<IWmiConnection> connect, string wql, TimeSpan timeout)
    {
        var rows = new List<WmiRow>();
        try
        {
            using var connection = connect();
            var clock = Stopwatch.StartNew();
            using var reader = connection.ExecuteQuery(wql);
            return ReadAll(reader, rows, clock, timeout)
                ? new(WmiQueryStatus.Available, rows.AsReadOnly())
                : new(WmiQueryStatus.TimedOut, rows.AsReadOnly(), "The provider query exceeded its timeout.");
        }
        catch (Exception exception) when (WmiError.IsProviderFailure(exception))
        {
            return new(WmiError.MapStatus(exception.HResult), rows.AsReadOnly(), exception.Message);
        }
    }

    /// <summary>Reads rows while the budget lasts.</summary>
    /// <param name="reader">The running query.</param>
    /// <param name="rows">The destination, which keeps the rows read before a failure.</param>
    /// <param name="clock">The time spent so far.</param>
    /// <param name="timeout">The budget.</param>
    /// <returns><see langword="true"/> when every row was read; <see langword="false"/> when the budget ran out.</returns>
    private static bool ReadAll(IWmiReader reader, List<WmiRow> rows, Stopwatch clock, TimeSpan timeout)
    {
        for (var remaining = timeout; remaining > TimeSpan.Zero; remaining = timeout - clock.Elapsed)
        {
            var read = reader.Read(remaining);
            if (read.Row is null)
            {
                return read.Status == WmiReadStatus.Completed;
            }

            rows.Add(read.Row);
        }

        return false;
    }
}
