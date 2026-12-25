// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;
using CP.ReactiveUI.Primitives.Windows.Desktop.Display;
using ReactiveUI.Primitives;

namespace CP.ReactiveUI.Primitives.Windows.Example.ConsoleDemo;

/// <summary>Renders and operates the interactive diagnostics command loop.</summary>
internal sealed class ConsoleDashboard : IDisposable
{
    /// <summary>The number of rows listed when a command gives no count.</summary>
    private const int DefaultListCount = 10;

    /// <summary>The largest number of rows a command may list.</summary>
    private const int MaximumListCount = 50;

    /// <summary>The longest wait accepted by the wait command, in seconds.</summary>
    private const int MaximumWaitSeconds = 300;

    /// <summary>The column width of a process identifier.</summary>
    private const int ProcessIdWidth = 6;

    /// <summary>The column width of a working-set size.</summary>
    private const int WorkingSetWidth = 11;

    /// <summary>The column width of a process name.</summary>
    private const int ProcessNameWidth = 24;

    /// <summary>The longest window title shown in the process list.</summary>
    private const int WindowTitleLength = 60;

    /// <summary>The column width of the primary or secondary display marker.</summary>
    private const int DisplayRoleWidth = 9;

    /// <summary>The column width of a display device name.</summary>
    private const int DeviceNameWidth = 18;

    /// <summary>The column width of a history entry number.</summary>
    private const int HistoryNumberWidth = 4;

    /// <summary>The column width of a log severity.</summary>
    private const int LevelWidth = 5;

    /// <summary>The column width of a snapshot label.</summary>
    private const int KeyWidth = 14;

    /// <summary>The text appended to a shortened value.</summary>
    private const string Ellipsis = "...";

    /// <summary>The writer that receives the dashboard's output.</summary>
    private static readonly TextWriter Output = Console.Out;

    /// <summary>Serializes writes so that colours and text of concurrent output do not mix.</summary>
    private static readonly Lock ConsoleSync = new();

    /// <summary>The characters that separate the words of a command line.</summary>
    private static readonly char[] CommandSeparators = [' '];

    /// <summary>The reactive dashboard state.</summary>
    private readonly DiagnosticsViewModel _viewModel;

    /// <summary>The event log.</summary>
    private readonly DiagnosticLog _log;

    /// <summary>The commands entered during this run.</summary>
    private readonly List<string> _history = new();

    /// <summary>The subscription that renders log events as they arrive.</summary>
    private readonly IDisposable _liveLogSubscription;

    /// <summary>The cancellation source of the command being run, if any.</summary>
    private CancellationTokenSource _activeCommand;

    /// <summary>Whether the command loop should stop.</summary>
    private bool _exitRequested;

    /// <summary>Non-zero once the dashboard has been disposed.</summary>
    private int _disposed;

    /// <summary>Initializes a new instance of the <see cref="ConsoleDashboard"/> class.</summary>
    /// <param name="viewModel">The reactive dashboard state.</param>
    /// <param name="log">The event log.</param>
    public ConsoleDashboard(DiagnosticsViewModel viewModel, DiagnosticLog log)
    {
        _viewModel = viewModel;
        _log = log;
        _liveLogSubscription = log.Entries.Subscribe(RenderLiveEvent);
    }

    /// <inheritdoc />
    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0)
        {
            return;
        }

        _activeCommand?.Cancel();
        _activeCommand?.Dispose();
        _activeCommand = null;
        _liveLogSubscription.Dispose();
    }

    /// <summary>Runs the command loop until the user exits.</summary>
    /// <returns>The process exit code.</returns>
    internal async Task<int> RunAsync()
    {
        ConsoleCancelEventHandler cancelHandler = OnCancelKeyPress;
        Console.CancelKeyPress += cancelHandler;
        try
        {
            RenderBanner();
            RenderHelp(compact: true);
            try
            {
                await RefreshAsync(CancellationToken.None).ConfigureAwait(false);
            }
            catch (Exception exception)
            {
                _log.Warning($"Initial snapshot is unavailable: {exception.Message}");
            }

            while (!_exitRequested)
            {
                WritePrompt();
                var input = Console.ReadLine();
                if (input is null)
                {
                    break;
                }

                input = input.Trim();
                if (input.Length == 0)
                {
                    continue;
                }

                _history.Add(input);
                var cancellation = new CancellationTokenSource();
                _activeCommand = cancellation;
                try
                {
                    await DispatchAsync(input, cancellation.Token).ConfigureAwait(false);
                }
                catch (OperationCanceledException)
                {
                    WriteLine("Command cancelled.", ConsoleColor.Yellow);
                }
                catch (Exception exception)
                {
                    _log.Error(exception.Message);
                    WriteLine($"Command failed: {exception.Message}", ConsoleColor.Red);
                }
                finally
                {
                    _activeCommand = null;
                    cancellation.Dispose();
                }
            }

            WriteLine("Dashboard stopped cleanly.", ConsoleColor.Cyan);
            return 0;
        }
        finally
        {
            Console.CancelKeyPress -= cancelHandler;
        }
    }

    /// <summary>Writes the largest processes by working set.</summary>
    /// <param name="count">The maximum number of rows.</param>
    /// <param name="cancellationToken">Cancels collection.</param>
    /// <returns>A task that completes when the rows are written.</returns>
    private static async Task RenderProcessesAsync(int count, CancellationToken cancellationToken)
    {
        var rows = await DiagnosticsService.GetProcessesAsync(count, cancellationToken).ConfigureAwait(false);
        WriteLine("PID     WORKING SET  PROCESS                   WINDOW", ConsoleColor.Cyan);
        foreach (var row in rows)
        {
            var size = DiagnosticsService.FormatBytes(row.WorkingSet);
            var name = Trim(row.Name, ProcessNameWidth);
            WriteLine($"{row.Id,ProcessIdWidth}  {size,WorkingSetWidth}  {name,-ProcessNameWidth}  {Trim(row.WindowTitle, WindowTitleLength)}");
        }
    }

    /// <summary>Writes the visible top-level windows.</summary>
    /// <param name="count">The maximum number of rows.</param>
    /// <param name="cancellationToken">Cancels collection.</param>
    /// <returns>A task that completes when the rows are written.</returns>
    private static async Task RenderWindowsAsync(int count, CancellationToken cancellationToken)
    {
        var rows = await DiagnosticsService.GetWindowsAsync(count, cancellationToken).ConfigureAwait(false);
        WriteLine($"Visible top-level windows ({rows.Count} shown)", ConsoleColor.Cyan);
        foreach (var row in rows)
        {
            WriteLine(row);
        }
    }

    /// <summary>Writes window handles streamed through a signal pipeline.</summary>
    /// <param name="count">The maximum number of handles.</param>
    /// <param name="cancellationToken">Cancels enumeration.</param>
    /// <returns>A task that completes when the handles are written.</returns>
    private static async Task RenderLeanSignalsAsync(int count, CancellationToken cancellationToken)
    {
        var rows = await DiagnosticsService.GetLeanSignalHandlesAsync(count, cancellationToken).ConfigureAwait(false);
        WriteLine("Handles streamed by CP.ReactiveUI.Primitives.Windows and Signal<T>:", ConsoleColor.Cyan);
        WriteLine(string.Join("  ", rows));
    }

    /// <summary>Writes a summary of the architecture the example shows.</summary>
    private static void RenderAbout()
    {
        WriteLine("ReactiveUI 28 console architecture", ConsoleColor.Cyan);
        WriteLine("  ReactiveObject + RaiseAndSetIfChanged reactive state");
        WriteLine("  ReactiveCommand sync/async commands, IsExecuting, ThrownExceptions, cancellation");
        WriteLine("  IActivatableViewModel + ViewModelActivator + WhenActivated/DisposeWith lifetimes");
        WriteLine("  WhenAnyValue + ObservableAsPropertyHelper derived status");
        WriteLine("  Lean Signal<T>, Signal.Every, Map, Keep, Unique, FlatMap, Recover, and ToTask pipelines");
        WriteLine("  Local Windows, Core, and Integrations APIs with no compatibility distribution");
    }

    /// <summary>Writes the connected displays and the virtual desktop bounds.</summary>
    private static void RenderDisplays()
    {
        var displays = DisplayTopology.GetSnapshot();
        WriteLine($"Displays ({displays.Count}); virtual desktop {DisplayTopology.ScreenBounds}", ConsoleColor.Cyan);
        foreach (var display in displays)
        {
            WriteLine($"  #{display.Index} {(display.IsPrimary ? "primary" : "secondary"),-DisplayRoleWidth} {display.DeviceName,-DeviceNameWidth} bounds {display.Bounds} work {display.WorkingArea}");
        }
    }

    /// <summary>Writes details of the process environment.</summary>
    private static void RenderEnvironment()
    {
        WriteLine("Read-only environment diagnostics", ConsoleColor.Cyan);
        WriteKeyValue("Current directory", Environment.CurrentDirectory);
        WriteKeyValue("System directory", Environment.SystemDirectory);
        WriteKeyValue("Command line", Environment.CommandLine);
        WriteKeyValue("Processors", Environment.ProcessorCount.ToString(CultureInfo.InvariantCulture));
        WriteKeyValue("64-bit OS/process", $"{Environment.Is64BitOperatingSystem}/{Environment.Is64BitProcess}");
        WriteKeyValue("Interactive", Environment.UserInteractive.ToString(CultureInfo.InvariantCulture));
    }

    /// <summary>Writes the command help.</summary>
    /// <param name="compact">Whether to write only the one-line hint.</param>
    private static void RenderHelp(bool compact)
    {
        if (compact)
        {
            WriteLine("Type 'help' for commands; 'refresh' captures now; 'quit' exits. Ctrl+C cancels work.", ConsoleColor.DarkGray);
            return;
        }

        WriteLine("\nCOMMANDS", ConsoleColor.Cyan);
        WriteLine("  status | refresh              Show the current/capture a new snapshot");
        WriteLine("  processes [n] | windows [n]   Inspect safe process/window metadata");
        WriteLine("  signals [n] | reactive [n]    Stream handles through lean Primitives signals");
        WriteLine("  displays | clipboard | env    Inspect display, clipboard, environment state");
        WriteLine("  cursor | citrix               Inspect input position or optional WFAPI");
        WriteLine("  watch [on|off]                Toggle periodic reactive snapshots");
        WriteLine("  awake [on|off]                Toggle a reversible system-sleep request");
        WriteLine("  wait <seconds>                Run a cancellable ReactiveCommand");
        WriteLine("  history [n] | events [n]      Show command history or bounded live log");
        WriteLine("  about | clear | quit          Architecture, screen, and lifecycle");
    }

    /// <summary>Writes the title banner.</summary>
    private static void RenderBanner()
    {
        WriteLine("╔══════════════════════════════════════════════════════════════════════╗", ConsoleColor.Cyan);
        WriteLine("║  CP.REACTIVEUI.PRIMITIVES.WINDOWS  •  DIAGNOSTICS & AUTOMATION     ║", ConsoleColor.Cyan);
        WriteLine("╚══════════════════════════════════════════════════════════════════════╝", ConsoleColor.Cyan);
    }

    /// <summary>Writes one log event in the colour of its severity.</summary>
    /// <param name="entry">The event.</param>
    private static void RenderEvent(DiagnosticLogEntry entry)
    {
        var color = entry.Level switch
        {
            "ERROR" => ConsoleColor.Red,
            "WARN" => ConsoleColor.Yellow,
            _ => ConsoleColor.DarkGray,
        };
        WriteLine($"[{entry.Timestamp:HH':'mm':'ss}] {entry.Level,-LevelWidth} {entry.Message}", color);
    }

    /// <summary>Reads the on or off argument of a toggle command.</summary>
    /// <param name="parts">The words of the command line.</param>
    /// <param name="current">The current state, which is inverted when there is no argument.</param>
    /// <returns>The requested state.</returns>
    /// <exception cref="ArgumentException">The argument is neither "on" nor "off".</exception>
    private static bool ParseToggle(string[] parts, bool current)
    {
        if (parts.Length < 2)
        {
            return !current;
        }

        if (string.Equals(parts[1], "on", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        if (string.Equals(parts[1], "off", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        throw new ArgumentException("Expected 'on' or 'off'.");
    }

    /// <summary>Reads the row count argument of a list command.</summary>
    /// <param name="parts">The words of the command line.</param>
    /// <returns>The row count, limited to the supported range.</returns>
    private static int ParseCount(string[] parts) =>
        parts.Length < 2 || !int.TryParse(parts[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out var count)
            ? DefaultListCount
            : Math.Max(1, Math.Min(MaximumListCount, count));

    /// <summary>Shortens a value to fit a column.</summary>
    /// <param name="value">The value, which may be null.</param>
    /// <param name="length">The maximum length.</param>
    /// <returns>The value, ending in an ellipsis when it was shortened.</returns>
    private static string Trim(string value, int length)
    {
        value ??= string.Empty;
        return value.Length <= length ? value : $"{value.Substring(0, length - Ellipsis.Length)}{Ellipsis}";
    }

    /// <summary>Writes a labelled value.</summary>
    /// <param name="key">The label.</param>
    /// <param name="value">The value.</param>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    private static void WriteKeyValue(string key, string value) => WriteLine($"  {key,-KeyWidth} {value}");

    /// <summary>Writes the command prompt.</summary>
    private static void WritePrompt()
    {
        lock (ConsoleSync)
        {
            TrySetColor(ConsoleColor.Green);
            Output.Write("\ndiag> ");
            TryResetColor();
        }
    }

    /// <summary>Writes a line, optionally in a colour.</summary>
    /// <param name="value">The text.</param>
    /// <param name="color">The foreground colour, or null to keep the current one.</param>
    private static void WriteLine(string value, ConsoleColor? color = null)
    {
        lock (ConsoleSync)
        {
            if (color.HasValue)
            {
                TrySetColor(color.Value);
            }

            Output.WriteLine(value);
            if (color.HasValue)
            {
                TryResetColor();
            }
        }
    }

    /// <summary>Sets the foreground colour when the console supports it.</summary>
    /// <param name="color">The colour.</param>
    private static void TrySetColor(ConsoleColor color)
    {
        try
        {
            Console.ForegroundColor = color;
        }
        catch (IOException)
        {
        }
    }

    /// <summary>Restores the default colours when the console supports it.</summary>
    private static void TryResetColor()
    {
        try
        {
            Console.ResetColor();
        }
        catch (IOException)
        {
        }
    }

    /// <summary>Clears the screen when the console supports it.</summary>
    private static void TryClear()
    {
        try
        {
            Console.Clear();
        }
        catch (IOException)
        {
        }
    }

    /// <summary>Runs one command line.</summary>
    /// <param name="input">The trimmed, non-empty command line.</param>
    /// <param name="cancellationToken">Cancels the command.</param>
    /// <returns>A task that completes when the command has finished.</returns>
    private Task DispatchAsync(string input, CancellationToken cancellationToken)
    {
        var parts = input.Split(CommandSeparators, StringSplitOptions.RemoveEmptyEntries);
        var command = parts[0].ToLowerInvariant();
        return command switch
        {
            "refresh" => RefreshAsync(cancellationToken),
            "processes" => RenderProcessesAsync(ParseCount(parts), cancellationToken),
            "windows" => RenderWindowsAsync(ParseCount(parts), cancellationToken),
            "reactive" or "signals" => RenderLeanSignalsAsync(ParseCount(parts), cancellationToken),
            "watch" => SetWatchAsync(parts, cancellationToken),
            "awake" => SetAwakeAsync(parts, cancellationToken),
            "wait" => WaitAsync(parts, cancellationToken),
            _ => RunImmediateCommand(command, parts),
        };
    }

    /// <summary>Runs a command that completes on the calling thread.</summary>
    /// <param name="command">The lower-case command name.</param>
    /// <param name="parts">The words of the command line.</param>
    /// <returns>A completed task.</returns>
    private Task RunImmediateCommand(string command, string[] parts)
    {
        Action action = command switch
        {
            "help" or "?" => static () => RenderHelp(compact: false),
            "status" => () => RenderSnapshot(_viewModel.LastSnapshot),
            "displays" => RenderDisplays,
            "clipboard" => static () => WriteLine(DiagnosticsService.GetClipboardDescription(includePreview: true), ConsoleColor.White),
            "environment" or "env" => RenderEnvironment,
            "cursor" => () => WriteLine($"Cursor (live 500 ms sample): {_viewModel.Cursor}", ConsoleColor.White),
            "citrix" => static () => WriteLine(DiagnosticsService.GetCitrixDescription(), ConsoleColor.White),
            "history" => () => RenderHistory(ParseCount(parts)),
            "events" or "logs" => () => RenderLog(ParseCount(parts)),
            "about" => RenderAbout,
            "clear" or "cls" => static () =>
            {
                TryClear();
                RenderBanner();
            },
            "quit" or "exit" => () => _exitRequested = true,
            _ => () => WriteLine($"Unknown command '{parts[0]}'. Type 'help' for the command list.", ConsoleColor.Yellow),
        };
        action();
        return Task.CompletedTask;
    }

    /// <summary>Captures a new snapshot and writes it.</summary>
    /// <param name="cancellationToken">Cancels the capture.</param>
    /// <returns>A task that completes when the snapshot is written.</returns>
    private async Task RefreshAsync(CancellationToken cancellationToken)
    {
        var snapshot = await _viewModel.Refresh.Execute().ToTask(cancellationToken).ConfigureAwait(false);
        RenderSnapshot(snapshot);
    }

    /// <summary>Turns automatic refresh on or off.</summary>
    /// <param name="parts">The words of the command line.</param>
    /// <param name="cancellationToken">Cancels the change.</param>
    /// <returns>A task that completes when the change is applied.</returns>
    private async Task SetWatchAsync(string[] parts, CancellationToken cancellationToken)
    {
        var enabled = ParseToggle(parts, _viewModel.IsWatching);
        _ = await _viewModel.SetWatching.Execute(enabled).ToTask(cancellationToken).ConfigureAwait(false);
        WriteLine($"Automatic three-second refresh is {(enabled ? "on" : "off")}.", ConsoleColor.Green);
    }

    /// <summary>Turns the system-sleep request on or off.</summary>
    /// <param name="parts">The words of the command line.</param>
    /// <param name="cancellationToken">Cancels the change.</param>
    /// <returns>A task that completes when the change is applied.</returns>
    private async Task SetAwakeAsync(string[] parts, CancellationToken cancellationToken)
    {
        var enabled = ParseToggle(parts, _viewModel.IsKeepingAwake);
        _ = await _viewModel.SetKeepingAwake.Execute(enabled).ToTask(cancellationToken).ConfigureAwait(false);
        WriteLine($"Safe system-sleep request is {(enabled ? "active" : "released")}.", ConsoleColor.Green);
    }

    /// <summary>Runs the cancellable wait command.</summary>
    /// <param name="parts">The words of the command line.</param>
    /// <param name="cancellationToken">Cancels the wait.</param>
    /// <returns>A task that completes when the wait ends.</returns>
    private async Task WaitAsync(string[] parts, CancellationToken cancellationToken)
    {
        if (parts.Length < 2
            || !double.TryParse(parts[1], NumberStyles.Float, CultureInfo.InvariantCulture, out var seconds)
            || seconds is not (>= 0 and <= MaximumWaitSeconds))
        {
            WriteLine($"Usage: wait <seconds>, from 0 through {MaximumWaitSeconds}. Press Ctrl+C to cancel.", ConsoleColor.Yellow);
            return;
        }

        var result = await _viewModel.Wait.Execute(TimeSpan.FromSeconds(seconds)).ToTask(cancellationToken).ConfigureAwait(false);
        WriteLine(result, ConsoleColor.Green);
    }

    /// <summary>Writes a snapshot.</summary>
    /// <param name="snapshot">The snapshot, or null when none has been captured.</param>
    private void RenderSnapshot(DiagnosticSnapshot snapshot)
    {
        if (snapshot is null)
        {
            WriteLine("No snapshot has been captured yet. Use 'refresh'.", ConsoleColor.Yellow);
            return;
        }

        WriteLine($"\n  WINDOWS DIAGNOSTIC SNAPSHOT  {snapshot.CapturedAt:yyyy-MM-dd HH':'mm':'ss zzz}", ConsoleColor.Cyan);
        WriteKeyValue("Reactive state", _viewModel.ActivityText);
        WriteKeyValue("Windows", snapshot.WindowsVersion);
        WriteKeyValue("CLR", snapshot.RuntimeVersion);
        WriteKeyValue("Identity", snapshot.Identity);
        WriteKeyValue("Process", snapshot.CurrentProcess);
        WriteKeyValue("Uptime", snapshot.ProcessUptime.ToString("g", CultureInfo.InvariantCulture));
        WriteKeyValue("Inventory", $"{snapshot.ProcessCount} processes | {snapshot.WindowCount} top-level windows | {snapshot.DisplayCount} displays");
        WriteKeyValue("Desktop", snapshot.DesktopBounds);
        WriteKeyValue("Cursor", snapshot.Cursor);
        WriteKeyValue("Foreground", snapshot.ForegroundWindow);
        WriteKeyValue("Clipboard", snapshot.Clipboard);
        WriteKeyValue("Theme", snapshot.Theme);
        WriteKeyValue("Internet", snapshot.Internet);
        WriteKeyValue("Documents", snapshot.Documents);
        WriteKeyValue("Native events", _viewModel.NativeEventCount.ToString(CultureInfo.InvariantCulture));
    }

    /// <summary>Writes the most recent commands.</summary>
    /// <param name="count">The maximum number of commands.</param>
    private void RenderHistory(int count)
    {
        var start = Math.Max(0, _history.Count - count);
        for (var index = start; index < _history.Count; index++)
        {
            WriteLine($"{index + 1,HistoryNumberWidth}  {_history[index]}");
        }
    }

    /// <summary>Writes the most recent log events.</summary>
    /// <param name="count">The maximum number of events.</param>
    private void RenderLog(int count)
    {
        foreach (var entry in _log.Snapshot(count))
        {
            RenderEvent(entry);
        }
    }

    /// <summary>Writes an event as it arrives, unless the dashboard is disposed.</summary>
    /// <param name="entry">The event.</param>
    private void RenderLiveEvent(DiagnosticLogEntry entry)
    {
        if (Volatile.Read(ref _disposed) != 0)
        {
            return;
        }

        RenderEvent(entry);
    }

    /// <summary>Cancels the running command on Ctrl+C, or requests exit when idle.</summary>
    /// <param name="sender">The event source.</param>
    /// <param name="args">The key press details.</param>
    private void OnCancelKeyPress(object sender, ConsoleCancelEventArgs args)
    {
        args.Cancel = true;
        var command = _activeCommand;
        if (command is not null)
        {
            command.Cancel();
            return;
        }

        _exitRequested = true;
        WriteLine("Exit requested; press Enter if the prompt is waiting.", ConsoleColor.Yellow);
    }
}
