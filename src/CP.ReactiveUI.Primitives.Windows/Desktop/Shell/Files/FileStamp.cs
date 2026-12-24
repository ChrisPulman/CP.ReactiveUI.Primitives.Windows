// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files;
#endif

/// <summary>Identifies one version of the content of a file.</summary>
/// <param name="Length">The size in bytes.</param>
/// <param name="LastWriteTimeUtc">The time of the last write.</param>
internal readonly record struct FileStamp(long Length, DateTime LastWriteTimeUtc);
