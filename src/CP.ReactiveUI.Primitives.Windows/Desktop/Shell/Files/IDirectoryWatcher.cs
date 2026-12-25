// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files;
#endif

/// <summary>Watches one folder until it is disposed or fails.</summary>
internal interface IDirectoryWatcher : IDisposable
{
    /// <summary>Starts to watch. From now on the changes go to the sink.</summary>
    /// <exception cref="IOException">The folder does not exist or cannot be opened.</exception>
    void Start();
}
