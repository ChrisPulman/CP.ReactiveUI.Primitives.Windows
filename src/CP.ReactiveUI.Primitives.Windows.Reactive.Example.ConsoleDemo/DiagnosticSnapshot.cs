// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace CP.ReactiveUI.Primitives.Windows.Reactive.Example.ConsoleDemo;

/// <summary>Contains a point-in-time diagnostic overview.</summary>
internal sealed class DiagnosticSnapshot
{
    /// <summary>Gets or sets when the snapshot was captured.</summary>
    public DateTimeOffset CapturedAt { get; set; }

    /// <summary>Gets or sets the Windows version.</summary>
    public string WindowsVersion { get; set; }

    /// <summary>Gets or sets the CLR version.</summary>
    public string RuntimeVersion { get; set; }

    /// <summary>Gets or sets the current process description.</summary>
    public string CurrentProcess { get; set; }

    /// <summary>Gets or sets the machine and user description.</summary>
    public string Identity { get; set; }

    /// <summary>Gets or sets the process count.</summary>
    public int ProcessCount { get; set; }

    /// <summary>Gets or sets the top-level window count.</summary>
    public int WindowCount { get; set; }

    /// <summary>Gets or sets the display count.</summary>
    public int DisplayCount { get; set; }

    /// <summary>Gets or sets the virtual desktop bounds.</summary>
    public string DesktopBounds { get; set; }

    /// <summary>Gets or sets the cursor description.</summary>
    public string Cursor { get; set; }

    /// <summary>Gets or sets the foreground-window description.</summary>
    public string ForegroundWindow { get; set; }

    /// <summary>Gets or sets the clipboard description.</summary>
    public string Clipboard { get; set; }

    /// <summary>Gets or sets the colors that the user selected for Windows and for apps.</summary>
    public string Theme { get; set; }

    /// <summary>Gets or sets the Internet access and the cost of the connection.</summary>
    public string Internet { get; set; }

    /// <summary>Gets or sets the free space of the Documents folder.</summary>
    public string Documents { get; set; }

    /// <summary>Gets or sets the process uptime.</summary>
    public TimeSpan ProcessUptime { get; set; }
}
