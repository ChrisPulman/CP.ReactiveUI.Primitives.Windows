// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using System.Runtime.ExceptionServices;

namespace CP.ReactiveUI.Primitives.Windows.Native.Kernel;

/// <summary>Forwards Restart Manager progress and holds a callback failure until the native call returns.</summary>
/// <param name="statusCallback">The callback that receives progress, or null.</param>
internal sealed class RestartManagerProgress(Action<uint> statusCallback)
{
    /// <summary>Stores the first exception thrown by the callback.</summary>
    private ExceptionDispatchInfo _failure;

    /// <summary>Creates a callback that never throws into its native caller.</summary>
    /// <returns>The callback, or null when there is no progress receiver.</returns>
    internal RmStatusCallback CreateCallback() => statusCallback is null ? null : Report;

    /// <summary>Throws the first exception that the callback raised.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal void ThrowIfFailed() => Volatile.Read(ref _failure)?.Throw();

    /// <summary>Forwards one progress value unless an earlier value failed.</summary>
    /// <param name="percentComplete">The completed percentage.</param>
    private void Report(uint percentComplete)
    {
        if (Volatile.Read(ref _failure) is not null)
        {
            return;
        }

        try
        {
            statusCallback(percentComplete);
        }
        catch (Exception exception)
        {
            Volatile.Write(ref _failure, ExceptionDispatchInfo.Capture(exception));
        }
    }
}
