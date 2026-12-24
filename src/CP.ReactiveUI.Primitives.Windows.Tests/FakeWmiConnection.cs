// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
#if REACTIVE_TEST_SHIM
using CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring;
#else
using CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring;
#endif

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Provides scripted WMI rows and records how the connection was used.</summary>
/// <param name="reads">The outcome of each read, in order.</param>
internal sealed class FakeWmiConnection(params Func<WmiRead>[] reads) : IWmiConnection
{
    /// <summary>Gets the outcome of every read after the scripted ones.</summary>
    internal WmiReadStatus Final { get; init; } = WmiReadStatus.Completed;

    /// <summary>Gets the output parameters of every method.</summary>
    internal WmiRow Output { get; init; } = new([]);

    /// <summary>Gets a value indicating whether submitting a query fails.</summary>
    internal bool RejectQueries { get; init; }

    /// <summary>Gets the last submitted query.</summary>
    internal string? Query { get; private set; }

    /// <summary>Gets the last method path.</summary>
    internal string? ObjectPath { get; private set; }

    /// <summary>Gets the last method name.</summary>
    internal string? Method { get; private set; }

    /// <summary>Gets the last method input.</summary>
    internal IReadOnlyDictionary<string, object>? Arguments { get; private set; }

    /// <summary>Gets the number of connection releases.</summary>
    internal int DisposeCount { get; private set; }

    /// <summary>Gets the number of reader releases.</summary>
    internal int ReaderDisposeCount { get; private set; }

    /// <summary>Gets the number of reads.</summary>
    internal int ReadCount { get; private set; }

    /// <inheritdoc />
    public IWmiReader ExecuteQuery(string wql)
    {
        Query = wql;
        return RejectQueries ? throw new WindowsManagementException(nameof(RejectQueries)) : new Reader(this, reads);
    }

    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IWmiReader ExecuteNotificationQuery(string wql) => ExecuteQuery(wql);

    /// <inheritdoc />
    public WmiRow InvokeMethod(string objectPath, string method, IReadOnlyDictionary<string, object> arguments, TimeSpan timeout)
    {
        ObjectPath = objectPath;
        Method = method;
        Arguments = arguments;
        return Output;
    }

    /// <inheritdoc />
    public void Dispose() => DisposeCount++;

    /// <summary>Creates a scripted read of one row.</summary>
    /// <param name="value">The value of the row's only property, named Value.</param>
    /// <returns>The scripted read.</returns>
    internal static Func<WmiRead> Row(object? value) =>
        () => new(WmiReadStatus.Row, CreateRow(("Value", value)));

    /// <summary>Creates a detached row.</summary>
    /// <param name="properties">The row properties.</param>
    /// <returns>The row.</returns>
    internal static WmiRow CreateRow(params (string Name, object? Value)[] properties)
    {
        Dictionary<string, object?> values = [with(StringComparer.OrdinalIgnoreCase)];
        foreach (var (name, value) in properties)
        {
            values[name] = value;
        }

        return new(values);
    }

    /// <summary>Plays the scripted reads.</summary>
    /// <param name="owner">The owning connection.</param>
    /// <param name="script">The scripted reads.</param>
    private sealed class Reader(FakeWmiConnection owner, Func<WmiRead>[] script) : IWmiReader
    {
        /// <inheritdoc />
        public WmiRead Read(TimeSpan timeout)
        {
            var index = owner.ReadCount++;
            return index < script.Length ? script[index]() : new(owner.Final);
        }

        /// <inheritdoc />
        public void Dispose() => owner.ReaderDisposeCount++;
    }
}
