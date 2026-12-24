// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Printing;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Printing;
#endif

/// <summary>Reads, observes and controls the printers of the current user.</summary>
/// <remarks>
/// The spooler functions can block for seconds, for example for an offline print server. So do not call the methods that return a value on
/// a user interface thread. The streams do all work on their own background thread and on the thread pool.
/// </remarks>
public static class PrinterMonitoring
{
    /// <summary>The value PRINTER_CHANGE_PRINTER.</summary>
    private const uint PrinterChanges = 0x000000FF;

    /// <summary>The value PRINTER_CHANGE_JOB.</summary>
    private const uint JobChanges = 0x0000FF00;

    /// <summary>The value JOB_CONTROL_PAUSE.</summary>
    private const uint PauseControl = 1;

    /// <summary>The value JOB_CONTROL_RESUME.</summary>
    private const uint ResumeControl = 2;

    /// <summary>The value JOB_CONTROL_RESTART. The value 3 is JOB_CONTROL_CANCEL, which Windows replaced with JOB_CONTROL_DELETE.</summary>
    private const uint RestartControl = 4;

    /// <summary>The value JOB_CONTROL_DELETE.</summary>
    private const uint DeleteControl = 5;

    /// <summary>The settings area that Windows reports after a change of the default printer.</summary>
    private const string DefaultPrinterArea = "windows";

    /// <summary>The print spooler of this computer.</summary>
    private static readonly WindowsPrinterApi Api = new();

    /// <summary>Lists the local printers and the printer connections of the user.</summary>
    /// <returns>The printers.</returns>
    /// <exception cref="NativeWin32Exception">Windows cannot list the printers.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static IReadOnlyList<PrinterInfo> GetPrinters() => Api.GetPrinters();

    /// <summary>Gets the default printer of the user.</summary>
    /// <returns>The printer name, or null when there is no default printer.</returns>
    /// <exception cref="NativeWin32Exception">Windows cannot read the default printer.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static string? GetDefaultPrinter() => Api.GetDefaultPrinter();

    /// <summary>Changes the default printer of the user.</summary>
    /// <param name="printerName">The name of an installed printer.</param>
    /// <exception cref="ArgumentException">The name is null, empty or white space.</exception>
    /// <exception cref="NativeWin32Exception">Windows does not know the printer, or a policy forbids the change.</exception>
    /// <remarks>Windows can change it back when the user turned on "Let Windows manage my default printer".</remarks>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static void SetDefaultPrinter(string printerName) => SetDefaultPrinter(Api, printerName);

    /// <summary>Reads the state and the jobs of a printer.</summary>
    /// <param name="printerName">The printer name.</param>
    /// <returns>The state of the queue.</returns>
    /// <exception cref="ArgumentException">The name is null, empty or white space.</exception>
    /// <exception cref="NativeWin32Exception">Windows does not know the printer (1801), or the spooler does not run (1722).</exception>
    public static PrintQueueSnapshot GetQueue(string printerName)
    {
        Throw.IfNullOrWhiteSpace(printerName, nameof(printerName));
        return Api.GetQueue(printerName);
    }

    /// <summary>Observes the printer list and the default printer. The current list comes first.</summary>
    /// <returns>A cold stream of printer lists. It ends with an error when the spooler stops.</returns>
    /// <remarks>
    /// All lists arrive on a thread pool thread, also the first one, which comes shortly after the subscription. Equal lists are not
    /// repeated. The stream watches the local print server and the default printer. A connection to a network printer that the user adds or
    /// removes does not belong to the local print server, so it can stay unnoticed until the next change.
    /// </remarks>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static IObservable<IReadOnlyList<PrinterInfo>> ObservePrinters() =>
        ReactiveSignal.Create<IReadOnlyList<PrinterInfo>>(static observer => WatchPrinters(Api, EnvironmentMonitor.EnvironmentChangeEvents, observer));

    /// <summary>Observes the state and the jobs of a printer. The current state comes first.</summary>
    /// <param name="printerName">The printer name.</param>
    /// <returns>A cold stream of queue states. It ends with an error when Windows does not know the printer or the spooler stops.</returns>
    /// <exception cref="ArgumentException">The name is null, empty or white space.</exception>
    /// <remarks>
    /// All states arrive on a thread pool thread, also the first one, which comes shortly after the subscription. Fast changes are joined,
    /// and equal states are not repeated. A finished job is missing in the next state. Each subscription has its own thread and its own
    /// registration at the spooler, so share the stream when several observers need it.
    /// </remarks>
    public static IObservable<PrintQueueSnapshot> ObserveQueue(string printerName)
    {
        Throw.IfNullOrWhiteSpace(printerName, nameof(printerName));
        return ReactiveSignal.Create<PrintQueueSnapshot>(observer => WatchQueue(Api, printerName, observer));
    }

    /// <summary>Sends a command to a print job.</summary>
    /// <param name="printerName">The printer name.</param>
    /// <param name="jobId">The <see cref="PrintJobInfo.JobId"/>.</param>
    /// <param name="command">The command.</param>
    /// <exception cref="ArgumentException">The name is null, empty or white space.</exception>
    /// <exception cref="ArgumentOutOfRangeException">The job is zero or negative, or the command is not defined.</exception>
    /// <exception cref="NativeWin32Exception">The job does not exist, or it belongs to another user and this user cannot manage documents (5).</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static void ControlJob(string printerName, int jobId, PrintJobCommand command) => ControlJob(Api, printerName, jobId, command);

    /// <summary>Checks the name and changes the default printer.</summary>
    /// <param name="api">The spooler functions.</param>
    /// <param name="printerName">The printer name.</param>
    internal static void SetDefaultPrinter(IPrinterApi api, string printerName)
    {
        Throw.IfNullOrWhiteSpace(printerName, nameof(printerName));
        PrinterNativeMethods.Check(api.SetDefaultPrinter(printerName));
    }

    /// <summary>Checks the arguments and sends a command to a print job.</summary>
    /// <param name="api">The spooler functions.</param>
    /// <param name="printerName">The printer name.</param>
    /// <param name="jobId">The job.</param>
    /// <param name="command">The command.</param>
    /// <exception cref="ArgumentOutOfRangeException">The job is zero or negative, or the command is not defined.</exception>
    internal static void ControlJob(IPrinterApi api, string printerName, int jobId, PrintJobCommand command)
    {
        Throw.IfNullOrWhiteSpace(printerName, nameof(printerName));
        Throw.IfNegativeOrZero(jobId, nameof(jobId));
        var control = command switch
        {
            PrintJobCommand.Pause => PauseControl,
            PrintJobCommand.Resume => ResumeControl,
            PrintJobCommand.Restart => RestartControl,
            PrintJobCommand.Delete => DeleteControl,
            _ => throw new ArgumentOutOfRangeException(nameof(command)),
        };
        PrinterNativeMethods.Check(api.ControlJob(printerName, unchecked((uint)jobId), control));
    }

    /// <summary>Watches the printer list and the default printer.</summary>
    /// <param name="api">The spooler functions.</param>
    /// <param name="settings">The changes of the Windows settings.</param>
    /// <param name="observer">The observer that receives the lists.</param>
    /// <returns>The subscription.</returns>
    internal static IDisposable WatchPrinters(IPrinterApi api, IObservable<EnvironmentChangedEventArgs> settings, IObserver<IReadOnlyList<PrinterInfo>> observer)
    {
        SnapshotSubscription<IReadOnlyList<PrinterInfo>> subscription = new(
            observer,
            (out IReadOnlyList<PrinterInfo> printers) =>
            {
                printers = api.GetPrinters();
                return true;
            },
            PrinterListComparer.Instance);
        DisposableBag registrations = new();
        subscription.Attach(registrations);
        registrations.Add(settings.Where(static change => string.Equals(change.Area, DefaultPrinterArea, StringComparison.OrdinalIgnoreCase))
            .Subscribe(_ => subscription.Signal(), subscription.Fail));

        // The window that receives the changes is created on its own thread after this method returned. A change before that is lost.
        registrations.Add(SharedMessageWindow.ObserveHandleChanges().Where(static window => window != 0).Subscribe(_ => subscription.Signal()));
        registrations.Add(api.Watch(null, PrinterChanges, subscription.Signal, subscription.Fail));
        return subscription;
    }

    /// <summary>Watches a print queue.</summary>
    /// <param name="api">The spooler functions.</param>
    /// <param name="printerName">The printer name.</param>
    /// <param name="observer">The observer that receives the states.</param>
    /// <returns>The subscription.</returns>
    internal static IDisposable WatchQueue(IPrinterApi api, string printerName, IObserver<PrintQueueSnapshot> observer)
    {
        SnapshotSubscription<PrintQueueSnapshot> subscription = new(
            observer,
            (out PrintQueueSnapshot queue) =>
            {
                queue = api.GetQueue(printerName);
                return true;
            },
            PrintQueueComparer.Instance);
        subscription.Attach(api.Watch(printerName, PrinterChanges | JobChanges, subscription.Signal, subscription.Fail));
        return subscription;
    }
}
