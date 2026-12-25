// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files;
#endif

/// <summary>One action of a file operation.</summary>
/// <param name="Action">What to do.</param>
/// <param name="SourcePath">The full path of the file or folder.</param>
/// <param name="DestinationDirectory">The full path of the folder to copy or move into, or null for the other actions.</param>
/// <param name="NewName">The new name, or null to keep the name.</param>
internal sealed record ShellFileOperationItem(ShellFileAction Action, string SourcePath, string? DestinationDirectory, string? NewName);
