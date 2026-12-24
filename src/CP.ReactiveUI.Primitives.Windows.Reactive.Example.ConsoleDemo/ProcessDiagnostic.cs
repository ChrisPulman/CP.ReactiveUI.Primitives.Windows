// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace CP.ReactiveUI.Primitives.Windows.Reactive.Example.ConsoleDemo;

/// <summary>Contains safe process-list data copied from a process handle.</summary>
internal sealed class ProcessDiagnostic
{
    /// <summary>Gets or sets the process identifier.</summary>
    public int Id { get; set; }

    /// <summary>Gets or sets the process name.</summary>
    public string Name { get; set; }

    /// <summary>Gets or sets the working set.</summary>
    public long WorkingSet { get; set; }

    /// <summary>Gets or sets the main-window title.</summary>
    public string WindowTitle { get; set; }
}
