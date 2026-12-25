// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.ObjectModel;
using System.Reactive;
using System.Reactive.Concurrency;
using System.Reactive.Linq;
using System.Windows.Media;
using CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Appearance;
using ReactiveUI.Binding.Reactive;
using ReactiveUI.Reactive;

namespace CP.ReactiveUI.Primitives.Windows.Reactive.Example.WpfExample;

/// <summary>Reactive presentation model for safe Windows interaction experiments.</summary>
[System.Diagnostics.DebuggerDisplay("{StatusText,nq}")]
public sealed class MainViewModel : ReactiveObject, IActivatableViewModel, IDisposable
{
    /// <summary>The largest number of events kept.</summary>
    private const int MaximumEventCount = 500;

    /// <summary>How long a filter must be unchanged before it is applied, in milliseconds.</summary>
    private const int FilterThrottleMilliseconds = 160;

    /// <summary>The Windows operations.</summary>
    private readonly IWindowsLabService _service;

    /// <summary>Schedules work on the UI thread.</summary>
    private readonly IScheduler _mainScheduler;

    /// <summary>All retained events, newest first.</summary>
    private readonly List<LabEvent> _allEvents = new();

    /// <summary>All discovered windows.</summary>
    private readonly List<WindowSnapshot> _allWindows = new();

    /// <summary>Holds the activity label.</summary>
    private readonly ObservableAsPropertyHelper<string> _activitySummary;

    /// <summary>Holds the guard label.</summary>
    private readonly ObservableAsPropertyHelper<string> _guardSummary;

    /// <summary>Non-zero once the view model has been disposed.</summary>
    private int _disposed;

    /// <summary>Initializes a new instance of the <see cref="MainViewModel"/> class.</summary>
    /// <param name="service">Windows laboratory operations.</param>
    /// <exception cref="ArgumentNullException">The Windows service is null.</exception>
    /// <exception cref="InvalidOperationException">There is no WPF UI synchronization context.</exception>
    internal MainViewModel(IWindowsLabService service)
    {
        _service = service ?? throw new ArgumentNullException(nameof(service));
        _mainScheduler = new SynchronizationContextScheduler(
            SynchronizationContext.Current ?? throw new InvalidOperationException("The view model must be created on the WPF UI thread."));

        RefreshEnvironmentCommand = ReactiveCommand.Create(RefreshEnvironment);
        RefreshForegroundCommand = ReactiveCommand.Create(RefreshForeground);
        SavePlacementCommand = ReactiveCommand.Create(SavePlacement);
        RestorePlacementCommand = ReactiveCommand.Create(RestorePlacement);
        CenterWindowCommand = ReactiveCommand.Create(CenterWindow);
        DisableGuardCommand = ReactiveCommand.Create(() => { GuardMode = WindowGuardMode.None; });
        GuardMoveCommand = ReactiveCommand.Create(() => { GuardMode = WindowGuardMode.Move; });
        GuardMoveResizeCommand = ReactiveCommand.Create(() => { GuardMode = WindowGuardMode.MoveAndResize; });
        DiscoverWindowsCommand = ReactiveCommand.CreateFromTask(DiscoverWindowsAsync);
        var canTargetWindow = this.WhenAnyValue(static viewModel => viewModel.SelectedWindow).Select(static window => window is not null);
        BringSelectedToForegroundCommand = ReactiveCommand.CreateFromTask(BringSelectedToForegroundAsync, canTargetWindow);
        ClearEventsCommand = ReactiveCommand.Create(ClearEvents);
        CaptureCursorCommand = ReactiveCommand.Create(CaptureCursor);
        CaptureDashboardCommand = ReactiveCommand.CreateFromTask(CaptureDashboardAsync);

        _guardSummary = this.WhenAnyValue(static viewModel => viewModel.GuardMode)
            .Select(static mode => mode switch
            {
                WindowGuardMode.Move => "MOVE GUARD ACTIVE · resize remains available",
                WindowGuardMode.MoveAndResize => "MOVE + RESIZE GUARD ACTIVE",
                _ => "No interaction guard",
            })
            .ToProperty(this, static viewModel => viewModel.GuardSummary);

        _activitySummary = this.WhenAnyValue(
                static viewModel => viewModel.EventCount,
                static viewModel => viewModel.ObserveKeyboard,
                static viewModel => viewModel.ObserveMouse,
                static viewModel => viewModel.ObserveWindowEvents,
                static (count, keyboard, mouse, windows) =>
                    $"{count} events · {(keyboard || mouse || windows ? "opt-in streams active" : "local streams only")}")
            .ToProperty(this, static viewModel => viewModel.ActivitySummary);

        this.WhenActivated(Activate);
    }

    /// <summary>Gets the activation controller used by ReactiveWindow.</summary>
    public ViewModelActivator Activator { get; } = new();

    /// <summary>Gets the filtered event collection.</summary>
    public ObservableCollection<LabEvent> FilteredEvents { get; } = new();

    /// <summary>Gets the filtered top-level window collection.</summary>
    public ObservableCollection<WindowSnapshot> FilteredWindows { get; } = new();

    /// <summary>Gets current display snapshots.</summary>
    public ObservableCollection<DisplaySnapshot> Displays { get; } = new();

    /// <summary>Gets the view interaction that renders the dashboard preview.</summary>
    public Interaction<Unit, ImageSource> CaptureDashboard { get; } = new();

    /// <summary>Gets the command that refreshes local HWND, DPI, display and foreground metrics.</summary>
    public ReactiveCommand<Unit, Unit> RefreshEnvironmentCommand { get; }

    /// <summary>Gets the command that refreshes only the foreground window.</summary>
    public ReactiveCommand<Unit, Unit> RefreshForegroundCommand { get; }

    /// <summary>Gets the command that stores the current native placement in memory.</summary>
    public ReactiveCommand<Unit, Unit> SavePlacementCommand { get; }

    /// <summary>Gets the command that restores the in-memory native placement.</summary>
    public ReactiveCommand<Unit, Unit> RestorePlacementCommand { get; }

    /// <summary>Gets the safe command that centers this window.</summary>
    public ReactiveCommand<Unit, Unit> CenterWindowCommand { get; }

    /// <summary>Gets the command that removes interaction guards.</summary>
    public ReactiveCommand<Unit, Unit> DisableGuardCommand { get; }

    /// <summary>Gets the command that blocks movement only.</summary>
    public ReactiveCommand<Unit, Unit> GuardMoveCommand { get; }

    /// <summary>Gets the command that blocks movement and resizing.</summary>
    public ReactiveCommand<Unit, Unit> GuardMoveResizeCommand { get; }

    /// <summary>Gets the command that discovers visible top-level windows.</summary>
    public ReactiveCommand<Unit, Unit> DiscoverWindowsCommand { get; }

    /// <summary>Gets the explicitly invoked command that requests foreground for the selected window.</summary>
    public ReactiveCommand<Unit, Unit> BringSelectedToForegroundCommand { get; }

    /// <summary>Gets the command that clears the local event history.</summary>
    public ReactiveCommand<Unit, Unit> ClearEventsCommand { get; }

    /// <summary>Gets the command that captures the current cursor visual.</summary>
    public ReactiveCommand<Unit, Unit> CaptureCursorCommand { get; }

    /// <summary>Gets the command that renders this dashboard to memory.</summary>
    public ReactiveCommand<Unit, Unit> CaptureDashboardCommand { get; }

    /// <summary>Gets or sets whether read-only global keyboard events are observed.</summary>
    public bool ObserveKeyboard
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>Gets or sets whether sampled read-only global mouse events are observed.</summary>
    public bool ObserveMouse
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>Gets or sets whether global window lifecycle and title events are observed.</summary>
    public bool ObserveWindowEvents
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>Gets or sets the reactive event filter.</summary>
    public string EventFilter
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value ?? string.Empty);
    } = string.Empty;

    /// <summary>Gets or sets the reactive top-level window filter.</summary>
    public string WindowFilter
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value ?? string.Empty);
    } = string.Empty;

    /// <summary>Gets or sets the active local interaction guard.</summary>
    public WindowGuardMode GuardMode
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>Gets or sets the selected native window snapshot.</summary>
    public WindowSnapshot SelectedWindow
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>Gets the current cursor preview.</summary>
    public ImageSource CursorPreview
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>Gets the in-memory dashboard preview.</summary>
    public ImageSource DashboardPreview
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>Gets the local window summary.</summary>
    public string WindowSummary
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    } = "Waiting for HWND initialization…";

    /// <summary>Gets the display topology summary.</summary>
    public string DisplaySummary
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    } = "Querying display topology…";

    /// <summary>Gets the foreground window summary.</summary>
    public string ForegroundSummary
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    } = "Querying the foreground window…";

    /// <summary>Gets the status bar text.</summary>
    public string StatusText
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    } = "Ready. Global observations are opt-in and read-only.";

    /// <summary>Gets the explorer result summary.</summary>
    public string ExplorerSummary
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    } = "Select Discover to inspect visible top-level windows.";

    /// <summary>Gets the derived guard state label.</summary>
    public string GuardSummary => _guardSummary.Value;

    /// <summary>Gets the derived activity label.</summary>
    public string ActivitySummary => _activitySummary.Value;

    /// <summary>Gets a framework summary compatible with all target frameworks.</summary>
    public string RuntimeSummary => $"CLR {Environment.Version} · ReactiveUI 28";

    /// <summary>Gets the retained event count.</summary>
    public int EventCount
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>Gets the filtered discovery count.</summary>
    public int WindowResultCount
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

        Activator.Dispose();
        _activitySummary.Dispose();
        _guardSummary.Dispose();
        RefreshEnvironmentCommand.Dispose();
        RefreshForegroundCommand.Dispose();
        SavePlacementCommand.Dispose();
        RestorePlacementCommand.Dispose();
        CenterWindowCommand.Dispose();
        DisableGuardCommand.Dispose();
        GuardMoveCommand.Dispose();
        GuardMoveResizeCommand.Dispose();
        DiscoverWindowsCommand.Dispose();
        BringSelectedToForegroundCommand.Dispose();
        ClearEventsCommand.Dispose();
        CaptureCursorCommand.Dispose();
        CaptureDashboardCommand.Dispose();
    }

    /// <summary>Creates the interaction guard for a mode.</summary>
    /// <param name="mode">The interaction to block.</param>
    /// <returns>The guard stream.</returns>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    internal IObservable<Unit> CreateWindowGuard(WindowGuardMode mode) => _service.CreateWindowGuard(mode);

    /// <summary>Reports that the interaction guard failed.</summary>
    /// <param name="exception">The failure.</param>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    internal void ReportGuardFailure(Exception exception) => ReportFailure("Window guard", exception);

    /// <summary>Observes the theme of Windows on the UI thread and adds each one to the event log.</summary>
    /// <returns>The theme stream.</returns>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    internal IObservable<ThemeSnapshot> ObserveTheme() =>
        _service.ObserveTheme()
            .ObserveOn(_mainScheduler)
            .Do(theme => AddEvent(new("Theme", DescribeTheme(theme))));

    /// <summary>Reports that the theme cannot be observed.</summary>
    /// <param name="exception">The failure.</param>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    internal void ReportThemeFailure(Exception exception) => ReportFailure("Theme", exception);

    /// <summary>Turns a source failure into an event.</summary>
    /// <param name="source">The source.</param>
    /// <param name="sourceName">The name shown in the event.</param>
    /// <returns>The protected stream.</returns>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    private static IObservable<LabEvent> SafeStream(IObservable<LabEvent> source, string sourceName) =>
        source.Catch<LabEvent, Exception>(exception =>
            Observable.Return(new LabEvent(sourceName, $"Unavailable: {exception.Message}")));

    /// <summary>Describes a theme in one line.</summary>
    /// <param name="theme">The theme.</param>
    /// <returns>The description.</returns>
    private static string DescribeTheme(ThemeSnapshot theme) => theme.IsHighContrast
        ? "A contrast theme is active."
        : $"Apps {theme.AppMode} · Windows {theme.SystemMode} · accent {System.Drawing.ColorTranslator.ToHtml(theme.Accent.Accent)}";

    /// <summary>Tests a value against a filter, ignoring case.</summary>
    /// <param name="value">The value.</param>
    /// <param name="filter">The filter; blank matches everything.</param>
    /// <returns>Whether the value matches.</returns>
    private static bool Matches(string value, string filter)
    {
#if NETFRAMEWORK
        return string.IsNullOrWhiteSpace(filter)
            || (!string.IsNullOrEmpty(value) && value.IndexOf(filter, StringComparison.OrdinalIgnoreCase) >= 0);
#else
        return string.IsNullOrWhiteSpace(filter)
            || (!string.IsNullOrEmpty(value) && value.Contains(filter, StringComparison.OrdinalIgnoreCase));
#endif
    }

    /// <summary>Attaches the subscriptions of one activation.</summary>
    /// <param name="disposables">Ties a subscription to the activation.</param>
    private void Activate(Action<IDisposable> disposables)
    {
        ObserveWindowStreams(disposables);
        ObserveWindowRequests(disposables);
        ObserveFilters(disposables);
        ObserveCommandErrors(disposables);

        RefreshEnvironment();
        AddEvent(new("Activation", "Subscriptions attached; disposal is tied to view activation."));
    }

    /// <summary>Feeds window, display and opted-in global events into the event log.</summary>
    /// <param name="disposables">Ties a subscription to the activation.</param>
    private void ObserveWindowStreams(Action<IDisposable> disposables)
    {
        Observable.Merge(
                SafeStream(_service.ObserveLocalWindowEvents(), "Window messages"),
                SafeStream(_service.ObserveDpiChanges(), "DPI"),
                SafeStream(_service.ObserveDisplayChanges(), "Display topology"))
            .ObserveOn(_mainScheduler)
            .Subscribe(AddEvent)
            .TrackWith(disposables);

        ObserveOptIn(
                this.WhenAnyValue(static viewModel => viewModel.ObserveWindowEvents),
                _service.ObserveWindowEvents,
                "WinEvent")
            .Subscribe(AddEvent)
            .TrackWith(disposables);
        ObserveOptIn(
                this.WhenAnyValue(static viewModel => viewModel.ObserveKeyboard),
                _service.ObserveKeyboardEvents,
                "Keyboard hook")
            .Subscribe(AddEvent)
            .TrackWith(disposables);
        ObserveOptIn(
                this.WhenAnyValue(static viewModel => viewModel.ObserveMouse),
                _service.ObserveMouseEvents,
                "Mouse hook")
            .Subscribe(AddEvent)
            .TrackWith(disposables);
    }

    /// <summary>Follows the notification icon and the global hot key. A refused hot key becomes an event, and the application goes on without it.</summary>
    /// <param name="disposables">Ties a subscription to the activation.</param>
    private void ObserveWindowRequests(Action<IDisposable> disposables)
    {
        AddEvent(new("Hot key", $"{_service.HotKeyName} brings this window to the front."));
        _service.ObserveHotKey()
            .ObserveOn(_mainScheduler)
            .Subscribe(HandleWindowRequest, exception => ReportFailure($"Hot key {_service.HotKeyName}", exception))
            .TrackWith(disposables);
        _service.ObserveNotificationIcon()
            .ObserveOn(_mainScheduler)
            .Subscribe(HandleWindowRequest, exception => ReportFailure("Notification icon", exception))
            .TrackWith(disposables);
    }

    /// <summary>Applies the filters once typing pauses.</summary>
    /// <param name="disposables">Ties a subscription to the activation.</param>
    private void ObserveFilters(Action<IDisposable> disposables)
    {
        this.WhenAnyValue(static viewModel => viewModel.EventFilter)
            .Throttle(TimeSpan.FromMilliseconds(FilterThrottleMilliseconds), TaskPoolScheduler.Default)
            .ObserveOn(_mainScheduler)
            .Subscribe(_ => ApplyEventFilter())
            .TrackWith(disposables);
        this.WhenAnyValue(static viewModel => viewModel.WindowFilter)
            .Throttle(TimeSpan.FromMilliseconds(FilterThrottleMilliseconds), TaskPoolScheduler.Default)
            .ObserveOn(_mainScheduler)
            .Subscribe(_ => ApplyWindowFilter())
            .TrackWith(disposables);
    }

    /// <summary>Reports the failures of the commands.</summary>
    /// <param name="disposables">Ties a subscription to the activation.</param>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    private void ObserveCommandErrors(Action<IDisposable> disposables) =>
        new IObservable<Exception>[]
            {
                RefreshEnvironmentCommand.ThrownExceptions,
                RefreshForegroundCommand.ThrownExceptions,
                SavePlacementCommand.ThrownExceptions,
                RestorePlacementCommand.ThrownExceptions,
                CenterWindowCommand.ThrownExceptions,
                DiscoverWindowsCommand.ThrownExceptions,
                BringSelectedToForegroundCommand.ThrownExceptions,
                CaptureCursorCommand.ThrownExceptions,
                CaptureDashboardCommand.ThrownExceptions,
            }
            .Merge()
            .ObserveOn(_mainScheduler)
            .Subscribe(exception => ReportFailure("Command", exception))
            .TrackWith(disposables);

    /// <summary>Observes a source only while its option is enabled.</summary>
    /// <param name="enabled">The option values.</param>
    /// <param name="sourceFactory">Creates the source.</param>
    /// <param name="sourceName">The name shown in failure events.</param>
    /// <returns>The events, delivered on the UI thread.</returns>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    private IObservable<LabEvent> ObserveOptIn(
        IObservable<bool> enabled,
        Func<IObservable<LabEvent>> sourceFactory,
        string sourceName) =>
        Observable.Switch(enabled.DistinctUntilChanged()
            .Select(isEnabled => isEnabled
                ? SafeStream(sourceFactory(), sourceName)
                : Observable.Empty<LabEvent>()))
            .ObserveOn(_mainScheduler);

    /// <summary>Reads the window and display metrics.</summary>
    private void RefreshEnvironment()
    {
        try
        {
            var snapshot = _service.GetEnvironment();
            WindowSummary = snapshot.WindowSummary;
            DisplaySummary = snapshot.DisplaySummary;
            ForegroundSummary = snapshot.ForegroundSummary;
            Displays.Clear();
            foreach (var display in snapshot.Displays)
            {
                Displays.Add(display);
            }

            StatusText = "Environment refreshed through Core and Reactive Windows APIs.";
            AddEvent(new("Environment", DisplaySummary));
        }
        catch (Exception exception)
        {
            ReportFailure("Environment", exception);
        }
    }

    /// <summary>Reads the foreground window.</summary>
    private void RefreshForeground()
    {
        try
        {
            var foreground = _service.GetForegroundWindow();
            ForegroundSummary = foreground is null
                ? "No foreground window was reported."
                : $"{foreground.Caption} · PID {foreground.ProcessId} · {foreground.HandleText}";
            StatusText = "Foreground snapshot refreshed without changing focus.";
        }
        catch (Exception exception)
        {
            ReportFailure("Foreground", exception);
        }
    }

    /// <summary>Remembers the window placement.</summary>
    private void SavePlacement()
    {
        try
        {
            _service.SavePlacement();
            StatusText = "Native WindowPlacement saved in memory.";
            AddEvent(new("Placement", "Current position and show state saved."));
        }
        catch (Exception exception)
        {
            ReportFailure("Save placement", exception);
        }
    }

    /// <summary>Restores the remembered window placement.</summary>
    private void RestorePlacement()
    {
        try
        {
            StatusText = _service.RestorePlacement()
                ? "Saved native placement restored."
                : "Save a placement before restoring it.";
            AddEvent(new("Placement", StatusText));
        }
        catch (Exception exception)
        {
            ReportFailure("Restore placement", exception);
        }
    }

    /// <summary>Centers the window.</summary>
    private void CenterWindow()
    {
        try
        {
            _service.CenterWindow();
            StatusText = "Window centered inside the current work area.";
        }
        catch (Exception exception)
        {
            ReportFailure("Center window", exception);
        }
    }

    /// <summary>Lists the top-level windows.</summary>
    /// <returns>A task that completes when the list is shown.</returns>
    private async Task DiscoverWindowsAsync()
    {
        try
        {
            var snapshots = await _service.DiscoverWindowsAsync();
            _allWindows.Clear();
            _allWindows.AddRange(snapshots);
            ApplyWindowFilter();
            StatusText = $"Discovered {_allWindows.Count} visible top-level window(s).";
            AddEvent(new("Discovery", StatusText));
        }
        catch (Exception exception)
        {
            ReportFailure("Window discovery", exception);
        }
    }

    /// <summary>Shows or closes the laboratory window.</summary>
    /// <param name="request">What the user requested.</param>
    private void HandleWindowRequest(WindowRequest request)
    {
        if (request == WindowRequest.Close)
        {
            _service.CloseLaboratory();
            return;
        }

        _service.ShowLaboratory();
        AddEvent(new("Laboratory", "Foreground requested for this window."));
    }

    /// <summary>Requests foreground for the selected window.</summary>
    /// <returns>A task that completes when the request has been made.</returns>
    private async Task BringSelectedToForegroundAsync()
    {
        try
        {
            var selected = SelectedWindow;
            await _service.BringToForegroundAsync(selected);
            StatusText = selected is null ? "Select a window first." : $"Foreground requested for {selected.Caption}.";
            AddEvent(new("Foreground", StatusText));
        }
        catch (Exception exception)
        {
            ReportFailure("Foreground request", exception);
        }
    }

    /// <summary>Captures the cursor preview.</summary>
    private void CaptureCursor()
    {
        try
        {
            var snapshot = _service.CaptureCursor();
            CursorPreview = snapshot.Image;
            StatusText = snapshot.Description;
            AddEvent(new("Cursor helper", StatusText));
        }
        catch (Exception exception)
        {
            ReportFailure("Cursor capture", exception);
        }
    }

    /// <summary>Renders the dashboard preview.</summary>
    /// <returns>A task that completes when the preview is shown.</returns>
    private async Task CaptureDashboardAsync()
    {
        try
        {
            DashboardPreview = await CaptureDashboard.Handle(Unit.Default);
            StatusText = "Dashboard rendered to an in-memory WPF BitmapSource.";
            AddEvent(new("Visual", StatusText));
        }
        catch (Exception exception)
        {
            ReportFailure("Dashboard preview", exception);
        }
    }

    /// <summary>Adds an event at the top of the log.</summary>
    /// <param name="item">The event.</param>
    private void AddEvent(LabEvent item)
    {
        _allEvents.Insert(0, item);
        if (_allEvents.Count > MaximumEventCount)
        {
            _allEvents.RemoveAt(_allEvents.Count - 1);
        }

        EventCount = _allEvents.Count;
        ApplyEventFilter();
    }

    /// <summary>Removes all events.</summary>
    private void ClearEvents()
    {
        _allEvents.Clear();
        FilteredEvents.Clear();
        EventCount = 0;
        StatusText = "Local event history cleared; active streams remain subscribed.";
    }

    /// <summary>Shows the events that match the filter.</summary>
    private void ApplyEventFilter()
    {
        FilteredEvents.Clear();
        foreach (var item in _allEvents)
        {
            if (Matches(item.Source, EventFilter) || Matches(item.Message, EventFilter))
            {
                FilteredEvents.Add(item);
            }
        }
    }

    /// <summary>Shows the windows that match the filter.</summary>
    private void ApplyWindowFilter()
    {
        FilteredWindows.Clear();
        foreach (var item in _allWindows)
        {
            if (Matches(item.Caption, WindowFilter)
                || Matches(item.ClassName, WindowFilter)
                || Matches(item.ProcessId.ToString(), WindowFilter)
                || Matches(item.HandleText, WindowFilter))
            {
                FilteredWindows.Add(item);
            }
        }

        WindowResultCount = FilteredWindows.Count;
        ExplorerSummary = $"{WindowResultCount} of {_allWindows.Count} window(s) match · selection is a read-only snapshot.";
    }

    /// <summary>Shows a failure in the status bar and the event log.</summary>
    /// <param name="source">What failed.</param>
    /// <param name="exception">The failure.</param>
    private void ReportFailure(string source, Exception exception)
    {
        StatusText = $"{source}: {exception.Message}";
        AddEvent(new(source, $"Error · {exception.Message}"));
    }
}
