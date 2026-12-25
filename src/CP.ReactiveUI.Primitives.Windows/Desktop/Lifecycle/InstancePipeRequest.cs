// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using Windows.Win32.Storage.FileSystem;
using Windows.Win32.System.Pipes;

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Lifecycle;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Lifecycle;
#endif

/// <summary>Describes a pipe that Windows creates.</summary>
/// <param name="Path">The full name of the pipe.</param>
/// <param name="OpenMode">The direction and the options of the server end.</param>
/// <param name="PipeMode">How the pipe transmits data, and which clients it accepts.</param>
/// <param name="OutputBufferSize">The space for data from the server, in bytes.</param>
/// <param name="InputBufferSize">The space for data from a client, in bytes.</param>
/// <param name="SecurityDescriptor">The owner and the access rights in the binary form.</param>
internal sealed record InstancePipeRequest(
    string Path,
    FILE_FLAGS_AND_ATTRIBUTES OpenMode,
    NAMED_PIPE_MODE PipeMode,
    uint OutputBufferSize,
    uint InputBufferSize,
    byte[] SecurityDescriptor);
