// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files;
#endif

/// <summary>Describes which files are complete.</summary>
/// <param name="Options">The folder and the filters.</param>
/// <param name="QuietPeriod">The time without a change before a file is checked.</param>
/// <param name="ExistingFiles">Whether the files that are already in the folder are reported.</param>
internal sealed record ReadyFileRequest(FileSystemMonitorOptions Options, TimeSpan QuietPeriod, ExistingFiles ExistingFiles);
