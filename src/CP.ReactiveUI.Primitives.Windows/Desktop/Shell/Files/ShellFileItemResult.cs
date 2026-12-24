// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files;
#endif

/// <summary>Reports the outcome for one file or folder.</summary>
[DebuggerDisplay("{Action} {SourcePath,nq}: {ErrorCode}")]
public sealed class ShellFileItemResult
{
    /// <summary>The user or an option skipped the item: <c>COPYENGINE_S_USER_IGNORED</c>. Windows does not count it as a failure.</summary>
    private const int Skipped = 0x00270005;

    /// <summary>Gets the action.</summary>
    public ShellFileAction Action { get; internal init; }

    /// <summary>Gets the path of the item before the action.</summary>
    public string SourcePath { get; internal init; } = string.Empty;

    /// <summary>
    /// Gets the new path, or the path in the Recycle Bin. <see langword="null"/> when there is none, for example after a failure or a permanent
    /// deletion.
    /// </summary>
    public string? ResultPath { get; internal init; }

    /// <summary>Gets the native <c>HRESULT</c>. Negative values are failures.</summary>
    public int ErrorCode { get; internal init; }

    /// <summary>Gets a value indicating whether the action was done. It is <see langword="false"/> after a failure and for a skipped item.</summary>
    public bool IsSuccess => ErrorCode is >= 0 and not Skipped;
}
