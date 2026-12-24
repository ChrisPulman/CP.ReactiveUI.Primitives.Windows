// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace CP.ReactiveUI.Primitives.Windows.Reactive.Example.WpfExample;

/// <summary>Current laboratory window and display metrics.</summary>
[System.Diagnostics.DebuggerDisplay("{WindowSummary,nq}")]
public sealed class EnvironmentSnapshot
{
    /// <summary>Gets or sets the window summary.</summary>
    public string WindowSummary { get; set; }

    /// <summary>Gets or sets the display summary.</summary>
    public string DisplaySummary { get; set; }

    /// <summary>Gets or sets the foreground summary.</summary>
    public string ForegroundSummary { get; set; }

    /// <summary>Gets or sets current displays.</summary>
    public IReadOnlyList<DisplaySnapshot> Displays { get; set; }
}
