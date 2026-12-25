// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files;
#endif

/// <summary>Knows the native results of an operation that a user or the application stopped.</summary>
internal static class ShellCancellation
{
    /// <summary>The operation was stopped: <c>E_ABORT</c>.</summary>
    internal const int Aborted = unchecked((int)0x80004004);

    /// <summary>The user closed a dialog: <c>ERROR_CANCELLED</c> as an <c>HRESULT</c>.</summary>
    private const int Cancelled = unchecked((int)0x800704C7);

    /// <summary>The user stopped the copy engine: <c>COPYENGINE_E_USER_CANCELLED</c>.</summary>
    private const int UserCancelled = unchecked((int)0x80270000);

    /// <summary>Decides whether a native result means that somebody stopped the operation.</summary>
    /// <param name="result">The native result.</param>
    /// <returns><see langword="true"/> for a stopped operation.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static bool IsCancelled(int result) => result is Aborted or Cancelled or UserCancelled;
}
