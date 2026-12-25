// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Taskbar;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Taskbar;
#endif

/// <summary>Describes the content of a jump list. Windows shows the categories first, then the documents, and the tasks at the bottom.</summary>
[System.Diagnostics.DebuggerDisplay("Tasks: {Tasks.Count}, categories: {Categories.Count}, documents: {Documents}")]
public sealed class JumpListContent
{
    /// <summary>Gets the Application User Model ID of the list, or <see langword="null" /> for the ID of this process.</summary>
    public string? ApplicationId { get; init; }

    /// <summary>Gets the tasks from top to bottom. The user cannot remove them.</summary>
    public IList<JumpListItem> Tasks { get; } = [];

    /// <summary>Gets the categories of the application from top to bottom.</summary>
    public IList<JumpListCategory> Categories { get; } = [];

    /// <summary>
    /// Gets the documents that Windows collects for this list. It shows only files whose type is registered for the application, and only
    /// while the user allows recent documents.
    /// </summary>
    public JumpListDocuments Documents { get; init; }
}
