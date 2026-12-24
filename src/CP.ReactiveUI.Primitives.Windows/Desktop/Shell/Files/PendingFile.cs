// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files;
#endif

/// <summary>A file that waits for its next check.</summary>
/// <param name="Path">The full path.</param>
/// <param name="Due">The time of the check.</param>
/// <param name="Attempts">The number of checks in which a program still wrote the file.</param>
/// <param name="Number">The position in the order of all plans, which decides between equal times.</param>
internal sealed record PendingFile(string Path, TimeSpan Due, int Attempts, long Number);
