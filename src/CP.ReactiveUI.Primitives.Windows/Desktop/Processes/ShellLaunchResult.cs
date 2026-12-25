// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Processes;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Processes;
#endif

/// <summary>Reports the outcome of a launch.</summary>
[DebuggerDisplay("{Status}: {ErrorCode}")]
public sealed class ShellLaunchResult
{
    /// <summary>The Windows error for a file that does not exist.</summary>
    private const int FileNotFound = 2;

    /// <summary>The Windows error for a folder that does not exist.</summary>
    private const int PathNotFound = 3;

    /// <summary>The Windows error for a denied access.</summary>
    private const int AccessDenied = 5;

    /// <summary>The Windows error for a share on a computer that does not exist.</summary>
    private const int NetworkPathNotFound = 53;

    /// <summary>The Windows error for a share that does not exist.</summary>
    private const int NetworkNameNotFound = 67;

    /// <summary>The Windows error for a name that no file can have.</summary>
    private const int InvalidName = 123;

    /// <summary>The Windows error for a path that no file can have.</summary>
    private const int InvalidPath = 161;

    /// <summary>The Windows error for a file type or address without an application.</summary>
    private const int NoAssociation = 1155;

    /// <summary>The Windows error for an operation that the user cancelled.</summary>
    private const int Cancelled = 1223;

    /// <summary>Initializes a new instance of the <see cref="ShellLaunchResult"/> class.</summary>
    /// <param name="outcome">The answer of Windows.</param>
    internal ShellLaunchResult(ShellLaunchOutcome outcome)
    {
        if (outcome.IsStarted)
        {
            ProcessId = outcome.ProcessId == 0 ? null : unchecked((int)outcome.ProcessId);
            return;
        }

        Status = outcome.ErrorCode switch
        {
            FileNotFound or PathNotFound or NetworkPathNotFound or NetworkNameNotFound or InvalidName or InvalidPath => ShellLaunchStatus.NotFound,
            AccessDenied => ShellLaunchStatus.AccessDenied,
            NoAssociation => ShellLaunchStatus.NoAssociation,
            Cancelled => ShellLaunchStatus.Cancelled,
            _ => ShellLaunchStatus.Failed,
        };
        ErrorCode = outcome.ErrorCode;
        Message = new Win32Exception(outcome.ErrorCode).Message;
    }

    /// <summary>Gets the outcome.</summary>
    public ShellLaunchStatus Status { get; }

    /// <summary>Gets the Windows error code, or 0 when the target was opened.</summary>
    public int ErrorCode { get; }

    /// <summary>Gets the message for the error code, or an empty text when the target was opened.</summary>
    public string Message { get; } = string.Empty;

    /// <summary>
    /// Gets the identifier of the started process. It is <see langword="null"/> when an application that was already running opened the
    /// target, and when Windows does not tell which process did.
    /// </summary>
    public int? ProcessId { get; }

    /// <summary>Gets a value indicating whether the target was opened.</summary>
    public bool IsSuccess => Status == ShellLaunchStatus.Started;
}
