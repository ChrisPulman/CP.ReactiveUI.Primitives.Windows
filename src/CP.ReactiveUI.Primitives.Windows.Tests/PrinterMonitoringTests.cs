// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using TUnit.Assertions.Enums;
#if REACTIVE_TEST_SHIM
using CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Printing;
#else
using CP.ReactiveUI.Primitives.Windows.Desktop.Printing;
#endif

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Verifies the argument checks and the streams of the printers with a spooler that the test controls.</summary>
public sealed class PrinterMonitoringTests
{
    /// <summary>The Windows error for a spooler that does not run.</summary>
    private const int SpoolerStopped = 1722;

    /// <summary>A printer name.</summary>
    private const string Printer = "printer";

    /// <summary>The longest wait.</summary>
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(30);

    /// <summary>Verifies invalid arguments are rejected and a command reaches the spooler.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ControlJob_Arguments_AreCheckedAsync()
    {
        var api = new FakePrinterApi();
        await Assert.That(static () => PrinterMonitoring.GetQueue(" ")).ThrowsExactly<ArgumentException>();
        await Assert.That(static () => PrinterMonitoring.SetDefaultPrinter(string.Empty)).ThrowsExactly<ArgumentException>();
        await Assert.That(static () => PrinterMonitoring.ObserveQueue(" ")).ThrowsExactly<ArgumentException>();
        await Assert.That(static () => PrinterMonitoring.ControlJob(" ", 1, PrintJobCommand.Pause)).ThrowsExactly<ArgumentException>();
        await Assert.That(() => PrinterMonitoring.ControlJob(api, Printer, -1, PrintJobCommand.Pause)).ThrowsExactly<ArgumentOutOfRangeException>();
        PrintJobCommand[] invalid = [PrintJobCommand.None, (PrintJobCommand)(-1), (PrintJobCommand)Six];
        foreach (var command in invalid)
        {
            await Assert.That(() => PrinterMonitoring.ControlJob(api, Printer, 1, command)).ThrowsExactly<ArgumentOutOfRangeException>();
        }

        PrintJobCommand[] valid = [PrintJobCommand.Pause, PrintJobCommand.Resume, PrintJobCommand.Restart, PrintJobCommand.Delete];
        foreach (var command in valid)
        {
            PrinterMonitoring.ControlJob(api, Printer, Two, command);
        }

        PrinterMonitoring.SetDefaultPrinter(api, Printer);
        await Assert.That(api.Commands).IsEquivalentTo(["printer 2 1", "printer 2 2", "printer 2 4", "printer 2 5", Printer], CollectionOrdering.Matching);

        var failing = new FakePrinterApi { Error = SpoolerStopped };
        await Assert.That(() => PrinterMonitoring.ControlJob(failing, Printer, 1, PrintJobCommand.Pause)).ThrowsExactly<Win32Exception>();
        await Assert.That(() => PrinterMonitoring.SetDefaultPrinter(failing, Printer)).ThrowsExactly<Win32Exception>();
    }

    /// <summary>Verifies the list is read after a printer change, a change of the default printer and a new window, and that equal lists are not repeated.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task WatchPrinters_Changes_AreDeliveredOnceAsync()
    {
        using var messages = new ManualObservable<WindowMessage>();
        using var handles = new ManualObservable<nint>();
        using var window = SharedMessageWindow.OverrideStreamsForTesting(messages, handles, 0);
        using var settings = new ManualObservable<EnvironmentChangedEventArgs>();
        var api = new FakePrinterApi();
        var recorder = new SnapshotRecorder<IReadOnlyList<PrinterInfo>>();
        using (PrinterMonitoring.WatchPrinters(api, settings, recorder))
        {
            _ = await recorder.WaitForValuesAsync(1);
            await Assert.That(api.WatchedPrinter).IsNull();
            await Assert.That(api.Filter).IsEqualTo(0xFFU);

            api.Printers = [new(Printer, false, false)];
            settings.OnNext(EnvironmentChangedEventArgs.Create(SystemParametersInfoActions.SPI_NONE, "intl"));
            settings.OnNext(EnvironmentChangedEventArgs.Create(SystemParametersInfoActions.SPI_NONE, "Windows"));
            _ = await recorder.WaitForValuesAsync(Two);

            // Only a window causes a read, and not its end.
            handles.OnNext(0);
            api.Printers = [new(Printer, true, false)];
            handles.OnNext(1);
            _ = await recorder.WaitForValuesAsync(Three);

            var reads = api.Reads;
            api.Changed();
            await Assert.That(SpinWait.SpinUntil(() => api.Reads > reads, Timeout)).IsTrue();
            api.Printers = [new("other", true, false)];
            api.Changed();
            var values = await recorder.WaitForValuesAsync(Four);
            await Assert.That(values.Length).IsEqualTo(Four);
            await Assert.That(values[Three][0].Name).IsEqualTo("other");
        }

        await Assert.That(api.IsReleased).IsTrue();
        await Assert.That(settings.HasObservers).IsFalse();
        await Assert.That(handles.HasObservers).IsFalse();
    }

    /// <summary>Verifies a failure of the settings stream and of the spooler end the stream and release everything.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task WatchPrinters_Failures_EndTheStreamAsync()
    {
        using var messages = new ManualObservable<WindowMessage>();
        using var handles = new ManualObservable<nint>();
        using var window = SharedMessageWindow.OverrideStreamsForTesting(messages, handles, 0);
        var api = new FakePrinterApi();
        var recorder = new SnapshotRecorder<IReadOnlyList<PrinterInfo>>();
        using var subscription = PrinterMonitoring.WatchPrinters(api, new FailingSettings(), recorder);
        await recorder.WaitForEndAsync();
        await Assert.That(recorder.Error).IsTypeOf<InvalidOperationException>();
        await Assert.That(api.IsReleased).IsTrue();

        using var otherSettings = new ManualObservable<EnvironmentChangedEventArgs>();
        var stopped = new FakePrinterApi();
        var other = new SnapshotRecorder<IReadOnlyList<PrinterInfo>>();
        using var otherSubscription = PrinterMonitoring.WatchPrinters(stopped, otherSettings, other);
        stopped.Failed(new Win32Exception(SpoolerStopped));
        await other.WaitForEndAsync();
        await Assert.That(other.Error).IsTypeOf<Win32Exception>();
        await Assert.That(otherSettings.HasObservers).IsFalse();
    }

    /// <summary>Verifies the queue is delivered once for each visible change, and that a failure ends the stream.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task WatchQueue_Changes_AreDeliveredOnceAsync()
    {
        var job = new PrintJobInfo(1, null, null, null, PrintJobConditions.Spooling, null, 1, 0, 0, null);
        var api = new FakePrinterApi { Queue = new(Printer, PrinterConditions.None, false, []) };
        var recorder = new SnapshotRecorder<PrintQueueSnapshot>();
        using var subscription = PrinterMonitoring.WatchQueue(api, Printer, recorder);
        _ = await recorder.WaitForValuesAsync(1);
        await Assert.That(api.WatchedPrinter).IsEqualTo(Printer);
        await Assert.That(api.Filter).IsEqualTo(0xFFFFU);

        PrintQueueSnapshot[] states =
        [
            new(Printer, PrinterConditions.PaperOut, false, []),
            new(Printer, PrinterConditions.PaperOut, true, []),
            new(Printer, PrinterConditions.PaperOut, true, [job]),
            new(Printer, PrinterConditions.PaperOut, true, [job with { Conditions = PrintJobConditions.Printing }]),
        ];
        var expected = 1;
        foreach (var state in states)
        {
            api.Queue = state;
            api.Changed();
            expected++;
            _ = await recorder.WaitForValuesAsync(expected);
        }

        api.Queue = new(Printer, PrinterConditions.PaperOut, true, [job with { Conditions = PrintJobConditions.Printing }]);
        var reads = api.Reads;
        api.Changed();
        await Assert.That(SpinWait.SpinUntil(() => api.Reads > reads, Timeout)).IsTrue();
        api.Failed(new Win32Exception(SpoolerStopped));
        await recorder.WaitForEndAsync();

        await Assert.That(recorder.Values.Length).IsEqualTo(expected);
        await Assert.That(recorder.Error).IsTypeOf<Win32Exception>();
        await Assert.That(api.IsReleased).IsTrue();
        await Assert.That(PrintQueueComparer.Instance.GetHashCode(states[Three])).IsEqualTo(1);
        await Assert.That(PrinterListComparer.Instance.GetHashCode([])).IsEqualTo(0);
    }

    /// <summary>A stream of settings that fails at once.</summary>
    private sealed class FailingSettings : IObservable<EnvironmentChangedEventArgs>
    {
        /// <inheritdoc />
        public IDisposable Subscribe(IObserver<EnvironmentChangedEventArgs> observer)
        {
            observer.OnError(new InvalidOperationException("settings"));
            return Scope.Create(static () => { });
        }
    }

    /// <summary>Provides printers without a spooler.</summary>
    private sealed class FakePrinterApi : IPrinterApi
    {
        /// <summary>The number of reads.</summary>
        private int _reads;

        /// <summary>Gets the signal of a change.</summary>
        internal Action Changed { get; private set; } = static () => { };

        /// <summary>Gets the signal of a failure.</summary>
        internal Action<Exception> Failed { get; private set; } = static _ => { };

        /// <summary>Gets or sets the printer list.</summary>
        internal PrinterInfo[] Printers { get; set; } = [];

        /// <summary>Gets or sets the queue.</summary>
        internal PrintQueueSnapshot Queue { get; set; } = new(Printer, PrinterConditions.None, false, []);

        /// <summary>Gets the error of the commands.</summary>
        internal int Error { get; init; }

        /// <summary>Gets the received commands.</summary>
        internal List<string> Commands { get; } = [];

        /// <summary>Gets the watched printer.</summary>
        internal string? WatchedPrinter { get; private set; }

        /// <summary>Gets the watched changes.</summary>
        internal uint Filter { get; private set; }

        /// <summary>Gets a value indicating whether the registration was released.</summary>
        internal bool IsReleased { get; private set; }

        /// <summary>Gets the number of reads.</summary>
        internal int Reads => Volatile.Read(ref _reads);

        /// <inheritdoc />
        public IReadOnlyList<PrinterInfo> GetPrinters()
        {
            _ = Interlocked.Increment(ref _reads);
            return Printers;
        }

        /// <inheritdoc />
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public string? GetDefaultPrinter() => null;

        /// <inheritdoc />
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int SetDefaultPrinter(string printerName) => Record(printerName);

        /// <inheritdoc />
        public PrintQueueSnapshot GetQueue(string printerName)
        {
            _ = Interlocked.Increment(ref _reads);
            return Queue;
        }

        /// <inheritdoc />
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int ControlJob(string printerName, uint jobId, uint command) => Record($"{printerName} {jobId} {command}");

        /// <inheritdoc />
        public IDisposable Watch(string? printerName, uint filter, Action changed, Action<Exception> failed)
        {
            WatchedPrinter = printerName;
            Filter = filter;
            Changed = changed;
            Failed = failed;
            changed();
            return Scope.Create(this, static api => api.IsReleased = true);
        }

        /// <summary>Records a command.</summary>
        /// <param name="command">The command.</param>
        /// <returns>The configured error.</returns>
        private int Record(string command)
        {
            Commands.Add(command);
            return Error;
        }
    }
}
