// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Reactive.Linq;
using System.Reactive.Threading.Tasks;
using CP.ReactiveUI.Primitives.Windows.Integrations.Citrix;
using CP.ReactiveUI.Primitives.Windows.Native;
using CP.ReactiveUI.Primitives.Windows.Native.UserInterface;
using CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Appearance;
using CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Clipboard;
using CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Display;
using CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files;
using CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring;
using CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Windows;
using ReactiveWindowsEnumerator = CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Windows.WindowsEnumerator;

namespace CP.ReactiveUI.Primitives.Windows.Reactive.Example.ConsoleDemo;

/// <summary>Collects read-only diagnostics through managed and local Windows APIs.</summary>
internal static class DiagnosticsService
{
    /// <summary>The number of attempts made to open the clipboard.</summary>
    private const int DefaultClipboardRetries = 3;

    /// <summary>The wait between attempts to open the clipboard, in milliseconds.</summary>
    private const int ClipboardRetryDelayMilliseconds = 25;

    /// <summary>The longest wait for the clipboard, in milliseconds.</summary>
    private const int ClipboardTimeoutMilliseconds = 500;

    /// <summary>The longest clipboard text preview.</summary>
    private const int PreviewLength = 120;

    /// <summary>The column width of a process identifier.</summary>
    private const int ProcessIdWidth = 6;

    /// <summary>The text appended to a shortened preview.</summary>
    private const string Ellipsis = "...";

    /// <summary>The text for a value that Windows does not know.</summary>
    private const string Unknown = "unknown";

    /// <summary>Captures a dashboard snapshot without blocking the command-loop thread.</summary>
    /// <param name="cancellationToken">Cancels the capture.</param>
    /// <returns>The captured snapshot.</returns>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    internal static Task<DiagnosticSnapshot> CaptureSnapshotAsync(CancellationToken cancellationToken) =>
        Task.Run(() => CaptureSnapshot(cancellationToken), cancellationToken);

    /// <summary>Returns processes ordered by descending working-set size.</summary>
    /// <param name="count">The maximum number of rows.</param>
    /// <param name="cancellationToken">Cancels collection.</param>
    /// <returns>The process diagnostics.</returns>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    internal static Task<ProcessDiagnostic[]> GetProcessesAsync(int count, CancellationToken cancellationToken) =>
        Task.Run(() => GetProcesses(count, cancellationToken), cancellationToken);

    /// <summary>Returns visible top-level windows from the primary primitives project.</summary>
    /// <param name="count">The maximum number of rows.</param>
    /// <param name="cancellationToken">Cancels collection.</param>
    /// <returns>Formatted window rows.</returns>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    internal static Task<List<string>> GetWindowsAsync(int count, CancellationToken cancellationToken) =>
        Task.Run(() => GetWindows(count, cancellationToken), cancellationToken);

    /// <summary>Enumerates window handles through the System.Reactive-flavoured local project.</summary>
    /// <param name="count">The maximum number of handles.</param>
    /// <param name="cancellationToken">Cancels enumeration.</param>
    /// <returns>Formatted native handles.</returns>
    internal static async Task<IReadOnlyList<string>> GetReactiveShimHandlesAsync(int count, CancellationToken cancellationToken)
    {
        var handles = await ReactiveWindowsEnumerator.ObserveWindowHandles()
            .Take(Math.Max(1, count))
            .Select(static handle => $"0x{handle.ToInt64():X}")
            .ToList()
            .ToTask(cancellationToken)
            .ConfigureAwait(false);
        return new System.Collections.ObjectModel.ReadOnlyCollection<string>(handles);
    }

    /// <summary>Reads a clipboard summary and a bounded text preview when available.</summary>
    /// <param name="includePreview">Whether to include clipboard text.</param>
    /// <returns>The clipboard description.</returns>
    internal static string GetClipboardDescription(bool includePreview)
    {
        var sequence = ClipboardNative.SequenceNumber;
        var hasOwner = ClipboardNative.HasOwner;
        var hasText = ClipboardNative.HasFormat((uint)StandardClipboardFormats.UnicodeText);
        var summary = $"sequence {sequence}, owner {(hasOwner ? "yes" : "no")}, Unicode text {(hasText ? "yes" : "no")}";
        if (!includePreview || !hasText)
        {
            return summary;
        }

        using var access = ClipboardNative.Access(
            IntPtr.Zero,
            DefaultClipboardRetries,
            TimeSpan.FromMilliseconds(ClipboardRetryDelayMilliseconds),
            TimeSpan.FromMilliseconds(ClipboardTimeoutMilliseconds));
        if (!access.CanAccess)
        {
            return $"{summary}; clipboard is busy";
        }

        var text = access.GetAsUnicodeString();
        text = text.Replace('\r', ' ').Replace('\n', ' ').Trim();
        if (text.Length > PreviewLength)
        {
            text = $"{text.Remove(PreviewLength - Ellipsis.Length)}{Ellipsis}";
        }

        return string.IsNullOrEmpty(text) ? $"{summary}; text is empty" : $"{summary}; preview: {text}";
    }

    /// <summary>Probes the optional Citrix integration.</summary>
    /// <returns>A non-throwing Citrix session description.</returns>
    internal static string GetCitrixDescription() =>
        !WinFrame.IsAvailable
            ? "Citrix WFAPI is not available (normal outside a Citrix session)."
            : $"Citrix state: {WinFrame.QuerySessionConnectState()}; client: {WinFrame.GetClientName() ?? Unknown}; address: {WinFrame.QueryClientAddress()?.ToIPAddress()?.ToString() ?? Unknown}";

    /// <summary>Formats a byte count for dashboard output.</summary>
    /// <param name="bytes">The byte count.</param>
    /// <returns>A compact size.</returns>
    internal static string FormatBytes(long bytes)
    {
        const double Megabyte = 1024D * 1024D;
        const double Gigabyte = Megabyte * 1024D;
        return bytes >= Gigabyte
            ? $"{bytes / Gigabyte:0.0} GiB"
            : $"{bytes / Megabyte:0.0} MiB";
    }

    /// <summary>Gathers the snapshot values.</summary>
    /// <param name="cancellationToken">Cancels the capture.</param>
    /// <returns>The captured snapshot.</returns>
    private static DiagnosticSnapshot CaptureSnapshot(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var processes = Process.GetProcesses();
        try
        {
            cancellationToken.ThrowIfCancellationRequested();
            using var currentProcess = Process.GetCurrentProcess();
            var displays = DisplayTopology.GetSnapshot();
            var windowCount = CountTopLevelWindows();
            var foreground = DescribeForegroundWindow();
            var cursor = User32Api.GetCursorLocation();
            return new()
            {
                CapturedAt = TimeProvider.System.GetLocalNow(),
                WindowsVersion = $"{WindowsVersion.WinVersion} (Windows 11+ {WindowsVersion.IsWindows11OrLater})",
                RuntimeVersion = Environment.Version.ToString(),
                CurrentProcess = $"{currentProcess.ProcessName} ({currentProcess.Id}), {FormatBytes(currentProcess.WorkingSet64)} working set",
                Identity = $"{Environment.UserDomainName}\\{Environment.UserName} on {Environment.MachineName}",
                ProcessCount = processes.Length,
                WindowCount = windowCount,
                DisplayCount = displays.Count,
                DesktopBounds = DisplayTopology.ScreenBounds.ToString(),
                Cursor = $"X={cursor.X}, Y={cursor.Y}",
                ForegroundWindow = foreground,
                Clipboard = GetClipboardDescription(includePreview: false),
                Theme = DescribeTheme(),
                Internet = DescribeInternetAccess(),
                Documents = DescribeDocumentsFolder(),
                ProcessUptime = TimeProvider.System.GetLocalNow().DateTime - currentProcess.StartTime,
            };
        }
        finally
        {
            foreach (var process in processes)
            {
                process.Dispose();
            }
        }
    }

    /// <summary>Describes the colors that the user selected.</summary>
    /// <returns>The modes and the accent color, or a note about the contrast theme.</returns>
    private static string DescribeTheme()
    {
        var theme = ThemeMonitor.GetSnapshot();
        var accent = theme.Accent.Accent;
        return theme.IsHighContrast
            ? "contrast theme"
            : $"apps {theme.AppMode}, Windows {theme.SystemMode}, accent #{accent.R:X2}{accent.G:X2}{accent.B:X2}";
    }

    /// <summary>Describes whether Windows reaches the Internet.</summary>
    /// <returns>The access and the cost, or the reason why Windows does not know them.</returns>
    private static string DescribeInternetAccess()
    {
        try
        {
            var network = NetworkMonitoring.CaptureConnectivity();
            return $"{(network.HasInternet ? "available" : "not available")}, metered {network.IsMetered switch { true => "yes", false => "no", _ => Unknown }}";
        }
        catch (System.ComponentModel.Win32Exception exception)
        {
            return $"{Unknown} ({exception.Message})";
        }
    }

    /// <summary>Describes the space for new files in the Documents folder, which the user or OneDrive can move to another drive.</summary>
    /// <returns>The free space and the path, or the reason why Windows cannot read them.</returns>
    private static string DescribeDocumentsFolder()
    {
        try
        {
            var space = StorageMonitoring.CaptureSpace(KnownFolderPaths.GetPath(KnownFolder.Documents));
            return $"{FormatBytes(space.AvailableBytes)} free of {FormatBytes(space.TotalBytes)} in {space.Directory}";
        }
        catch (System.ComponentModel.Win32Exception exception)
        {
            return $"{Unknown} ({exception.Message})";
        }
    }

    /// <summary>Counts the top-level windows.</summary>
    /// <returns>The number of windows.</returns>
    private static int CountTopLevelWindows()
    {
        var count = 0;
        foreach (var _ in WindowsEnumerator.EnumerateWindows((IInteropWindow)null))
        {
            count++;
        }

        return count;
    }

    /// <summary>Reads the process list.</summary>
    /// <param name="count">The maximum number of rows.</param>
    /// <param name="cancellationToken">Cancels collection.</param>
    /// <returns>The processes with the largest working sets.</returns>
    private static ProcessDiagnostic[] GetProcesses(int count, CancellationToken cancellationToken)
    {
        var rows = new List<ProcessDiagnostic>();
        var processes = Process.GetProcesses();
        try
        {
            foreach (var process in processes)
            {
                cancellationToken.ThrowIfCancellationRequested();
                try
                {
                    rows.Add(new() { Id = process.Id, Name = process.ProcessName, WorkingSet = process.WorkingSet64, WindowTitle = process.MainWindowTitle });
                }
                catch (InvalidOperationException)
                {
                }
                catch (System.ComponentModel.Win32Exception)
                {
                }
            }
        }
        finally
        {
            foreach (var process in processes)
            {
                process.Dispose();
            }
        }

        rows.Sort(static (left, right) => right.WorkingSet.CompareTo(left.WorkingSet));
        return rows.GetRange(0, Math.Min(rows.Count, Math.Max(1, count))).ToArray();
    }

    /// <summary>Formats the visible top-level windows that have a caption.</summary>
    /// <param name="count">The maximum number of rows.</param>
    /// <param name="cancellationToken">Cancels collection.</param>
    /// <returns>Formatted window rows.</returns>
    private static List<string> GetWindows(int count, CancellationToken cancellationToken)
    {
        var rows = new List<string>();
        foreach (var window in WindowsEnumerator.EnumerateWindows((IInteropWindow)null))
        {
            cancellationToken.ThrowIfCancellationRequested();
            try
            {
                if (!window.IsVisible(forceUpdate: true))
                {
                    continue;
                }

                var caption = window.GetCaption(forceUpdate: true);
                if (string.IsNullOrWhiteSpace(caption))
                {
                    continue;
                }

                rows.Add($"0x{window.Handle.ToInt64():X}  PID {window.GetProcessId(forceUpdate: true),ProcessIdWidth}  {caption}");
                if (rows.Count >= Math.Max(1, count))
                {
                    break;
                }
            }
            catch (InvalidOperationException)
            {
            }
            catch (System.ComponentModel.Win32Exception)
            {
            }
        }

        return rows;
    }

    /// <summary>Describes the window that has the focus.</summary>
    /// <returns>The handle, process and caption, or "none".</returns>
    private static string DescribeForegroundWindow()
    {
        var handle = User32Api.GetForegroundWindow();
        if (handle == IntPtr.Zero)
        {
            return "none";
        }

        var window = InteropWindowFactory.CreateFor(handle);
        var caption = window.GetCaption(forceUpdate: true);
        var processId = window.GetProcessId(forceUpdate: true);
        return $"0x{handle.ToInt64():X}, PID {processId}, {caption}";
    }
}
