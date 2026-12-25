// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.System.JobObjects;

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Processes;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Processes;
#endif

/// <summary>Owns a completion port that receives the messages of a job.</summary>
internal sealed class ProcessJobPort : SafeHandleZeroOrMinusOneIsInvalid
{
    /// <summary>Initializes a new instance of the <see cref="ProcessJobPort"/> class.</summary>
    /// <param name="port">The port, or zero when Windows could not create one.</param>
    /// <param name="ownsHandle">Whether this object closes the port.</param>
    internal ProcessJobPort(IntPtr port, bool ownsHandle)
        : base(ownsHandle) => SetHandle(port);

    /// <summary>Creates the native structure that connects a job with this port. The caller keeps this object alive.</summary>
    /// <param name="key">The key of the messages.</param>
    /// <returns>The native structure.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal unsafe JOBOBJECT_ASSOCIATE_COMPLETION_PORT CreateConnection(ulong key) => new() { CompletionKey = (void*)key, CompletionPort = (HANDLE)handle };

    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    protected override bool ReleaseHandle() => PInvoke.CloseHandle((HANDLE)handle);
}
