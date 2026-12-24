// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Reactive.Disposables;
using System.Reactive.Linq;
using CP.ReactiveUI.Primitives.Windows.Native.UserInterface;
using CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Clipboard;
using CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Display;
using CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Messaging;
using CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Power;
using CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Windows;
using ReactiveUI.Binding.Reactive;
using ReactiveUI.Reactive;
using RxVoid = System.Reactive.Unit;

namespace CP.ReactiveUI.Primitives.Windows.Reactive.Example.ConsoleDemo;

/// <summary>Owns the dashboard's reactive state, commands, activation, and native subscriptions.</summary>
internal sealed class DiagnosticsViewModel : ReactiveObject, IActivatableViewModel, IDisposable
{
    /// <summary>The interval between cursor samples, in milliseconds.</summary>
    private const int CursorSampleMilliseconds = 500;

    /// <summary>The interval between automatic snapshots, in seconds.</summary>
    private const int AutomaticRefreshSeconds = 3;

    /// <summary>The event log.</summary>
    private readonly DiagnosticLog _log;

    /// <summary>Holds the derived status text.</summary>
    private readonly ObservableAsPropertyHelper<string> _activityText;

    /// <summary>Non-zero once the view model has been disposed.</summary>
    private int _disposed;

    /// <summary>Initializes a new instance of the <see cref="DiagnosticsViewModel"/> class.</summary>
    /// <param name="log">The event log.</param>
    public DiagnosticsViewModel(DiagnosticLog log)
    {
        _log = log;
        Activator = new();
        Refresh = ReactiveCommand.CreateFromTask(DiagnosticsService.CaptureSnapshotAsync);
        Wait = ReactiveCommand.CreateFromTask<TimeSpan, string>(WaitAsync);
        SetWatching = ReactiveCommand.Create<bool, bool>(enabled => IsWatching = enabled);
        SetKeepingAwake = ReactiveCommand.Create<bool, bool>(SetAwake);

        _activityText = this.WhenAnyValue(
                static model => model.IsBusy,
                static model => model.IsWatching,
                static model => model.IsKeepingAwake,
                static (busy, watching, awake) => busy ? "BUSY" : $"READY | watch {(watching ? "on" : "off")} | awake {(awake ? "on" : "off")}")
            .ToProperty(this, static model => model.ActivityText, initialValue: "STARTING");

        this.WhenActivated(disposables =>
        {
            ObserveCommandState(disposables);
            ObserveWindowsEvents(disposables);
            ObserveCursor(disposables);
            ObserveAutomaticRefresh(disposables);
            _log.Info("Reactive activation started; native subscriptions are live.");
            disposables(Disposable.Create(_log, static log => log.Info("Reactive activation stopped; subscriptions disposed.")));
        });
    }

    /// <inheritdoc />
    public ViewModelActivator Activator { get; }

    /// <summary>Gets the command that captures a diagnostic snapshot.</summary>
    public ReactiveCommand<RxVoid, DiagnosticSnapshot> Refresh { get; }

    /// <summary>Gets the cancellable wait command.</summary>
    public ReactiveCommand<TimeSpan, string> Wait { get; }

    /// <summary>Gets the command that controls automatic snapshots.</summary>
    public ReactiveCommand<bool, bool> SetWatching { get; }

    /// <summary>Gets the command that controls the Windows execution-state request.</summary>
    public ReactiveCommand<bool, bool> SetKeepingAwake { get; }

    /// <summary>Gets a derived status produced by <c>WhenAnyValue</c> and <c>ToProperty</c>.</summary>
    public string ActivityText => _activityText.Value;

    /// <summary>Gets the most recent snapshot.</summary>
    public DiagnosticSnapshot LastSnapshot
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>Gets a value indicating whether a command is executing.</summary>
    public bool IsBusy
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>Gets a value indicating whether periodic refresh is active.</summary>
    public bool IsWatching
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>Gets a value indicating whether Windows has been asked to keep the system awake.</summary>
    public bool IsKeepingAwake
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>Gets the latest display count reported by the topology observable.</summary>
    public int DisplayCount
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>Gets the latest sampled cursor location.</summary>
    public string Cursor
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    } = "unknown";

    /// <summary>Gets the number of native events seen during this activation.</summary>
    public int NativeEventCount
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <inheritdoc />
    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0)
        {
            return;
        }

        if (IsKeepingAwake)
        {
            _ = SystemStateApi.AllowSleep();
            IsKeepingAwake = false;
        }

        Refresh.Dispose();
        Wait.Dispose();
        SetWatching.Dispose();
        SetKeepingAwake.Dispose();
        _activityText.Dispose();
    }

    /// <summary>Waits for a duration without blocking a thread.</summary>
    /// <param name="duration">How long to wait.</param>
    /// <param name="cancellationToken">Cancels the wait.</param>
    /// <returns>A description of the completed wait.</returns>
    private static async Task<string> WaitAsync(TimeSpan duration, CancellationToken cancellationToken)
    {
        await Task.Delay(duration, cancellationToken).ConfigureAwait(false);
        return $"Waited {duration.TotalSeconds:0.###} seconds without blocking the dashboard thread.";
    }

    /// <summary>Requests or releases system-sleep prevention.</summary>
    /// <param name="enabled">Whether the system should be kept awake.</param>
    /// <returns>The requested state.</returns>
    private bool SetAwake(bool enabled)
    {
        _ = enabled ? SystemStateApi.PreventSystemSleep() : SystemStateApi.AllowSleep();
        IsKeepingAwake = enabled;
        _log.Info(enabled ? "System-sleep prevention enabled." : "System-sleep prevention released.");
        return enabled;
    }

    /// <summary>Follows the results, progress and failures of the commands.</summary>
    /// <param name="register">Ties a subscription to the activation.</param>
    private void ObserveCommandState(Action<IDisposable> register)
    {
        register(Refresh.IsExecuting.Subscribe(executing => IsBusy = executing));
        register(Refresh.Subscribe(snapshot =>
        {
            LastSnapshot = snapshot;
            DisplayCount = snapshot.DisplayCount;
        }));
        register(Refresh.ThrownExceptions.Subscribe(exception => _log.Error($"Refresh failed: {exception.Message}")));
        register(Wait.ThrownExceptions
            .Where(static exception => exception is not OperationCanceledException)
            .Subscribe(exception => _log.Error($"Wait failed: {exception.Message}")));
        register(SetKeepingAwake.ThrownExceptions.Subscribe(exception => _log.Error($"Power request failed: {exception.Message}")));
    }

    /// <summary>Records display, clipboard, environment and session changes.</summary>
    /// <param name="register">Ties a subscription to the activation.</param>
    private void ObserveWindowsEvents(Action<IDisposable> register)
    {
        register(ObserveSafely(
            DisplayTopology.ObserveChanges,
            displays =>
            {
                DisplayCount = displays.Count;
                RecordNativeEvent($"Display topology changed: {displays.Count} display(s).");
            },
            "display topology"));
        register(Observable.Interval(TimeSpan.FromSeconds(1))
            .Select(static _ => ClipboardNative.SequenceNumber)
            .DistinctUntilChanged()
            .Skip(1)
            .Subscribe(
                sequence => RecordNativeEvent($"Clipboard sequence changed to {sequence}."),
                exception => _log.Warning($"Clipboard polling stopped: {exception.Message}")));
        register(ObserveSafely(
            static () => EnvironmentMonitor.EnvironmentChangeEvents,
            change => RecordNativeEvent($"Environment changed: {change.Area ?? "unspecified"} ({change.SystemParametersInfoAction})."),
            "environment"));

        var sessionListener = new WindowsSessionListener();
        register(sessionListener);
        register(ObserveSafely(
            sessionListener.ObserveSessionChanges,
            change => RecordNativeEvent($"Session {change.SessionId}: {change.EventType}."),
            "session"));
    }

    /// <summary>Samples the cursor position.</summary>
    /// <param name="register">Ties a subscription to the activation.</param>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    private void ObserveCursor(Action<IDisposable> register) =>
        register(Observable.Interval(TimeSpan.FromMilliseconds(CursorSampleMilliseconds))
            .Select(static _ => User32Api.GetCursorLocation())
            .DistinctUntilChanged()
            .Subscribe(
                point => Cursor = $"X={point.X}, Y={point.Y}",
                exception => _log.Warning($"Cursor sampling stopped: {exception.Message}")));

    /// <summary>Refreshes periodically while watching is on.</summary>
    /// <param name="register">Ties a subscription to the activation.</param>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    private void ObserveAutomaticRefresh(Action<IDisposable> register) =>
        register(Observable.Interval(TimeSpan.FromSeconds(AutomaticRefreshSeconds))
            .Where(_ => IsWatching && !IsBusy)
            .SelectMany(_ => Refresh.Execute().Catch<DiagnosticSnapshot, Exception>(exception =>
            {
                _log.Warning($"Automatic refresh skipped: {exception.Message}");
                return Observable.Empty<DiagnosticSnapshot>();
            }))
            .Subscribe());

    /// <summary>Subscribes to a source, logging instead of failing when it is unavailable.</summary>
    /// <typeparam name="T">The type of the source values.</typeparam>
    /// <param name="sourceFactory">Creates the source.</param>
    /// <param name="onNext">Handles each value.</param>
    /// <param name="name">The stream name used in warnings.</param>
    /// <returns>The subscription, or an empty one when the source could not start.</returns>
    private IDisposable ObserveSafely<T>(Func<IObservable<T>> sourceFactory, Action<T> onNext, string name)
    {
        try
        {
            return sourceFactory().Subscribe(onNext, exception => _log.Warning($"The {name} stream is unavailable: {exception.Message}"));
        }
        catch (Exception exception)
        {
            _log.Warning($"The {name} stream could not start: {exception.Message}");
            return Disposable.Empty;
        }
    }

    /// <summary>Counts and logs a native event.</summary>
    /// <param name="message">The log message.</param>
    private void RecordNativeEvent(string message)
    {
        NativeEventCount++;
        _log.Info(message);
    }
}
