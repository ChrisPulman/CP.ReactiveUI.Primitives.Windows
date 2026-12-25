// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Processes;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Processes;
#endif

/// <summary>Collects the messages of a command for <see cref="ProcessCommand.RunAsync(CancellationToken)"/>.</summary>
/// <param name="cancellationToken">The token that can cancel the outcome.</param>
internal sealed class ProcessResultCollector(CancellationToken cancellationToken) : IObserver<ProcessMessage>
{
    /// <summary>The lines of the standard output.</summary>
    private readonly List<string> _output = [];

    /// <summary>The lines of the standard error.</summary>
    private readonly List<string> _errors = [];

    /// <summary>The outcome.</summary>
    private readonly TaskCompletionSource<ProcessResult> _result = new(TaskCreationOptions.RunContinuationsAsynchronously);

    /// <summary>The exit code.</summary>
    private int _exitCode;

    /// <summary>Gets the outcome.</summary>
    internal Task<ProcessResult> Result => _result.Task;

    /// <inheritdoc />
    public void OnNext(ProcessMessage value)
    {
        switch (value.Kind)
        {
            case ProcessMessageKind.Output:
                {
                    _output.Add(value.Line!);
                    break;
                }

            case ProcessMessageKind.Error:
                {
                    _errors.Add(value.Line!);
                    break;
                }

            default:
                {
                    _exitCode = value.ExitCode.GetValueOrDefault();
                    break;
                }
        }
    }

    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void OnError(Exception error) => _ = _result.TrySetException(error);

    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void OnCompleted() => _ = _result.TrySetResult(new(_exitCode, _output.AsReadOnly(), _errors.AsReadOnly()));

    /// <summary>Cancels the outcome.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal void Cancel() => _ = _result.TrySetCanceled(cancellationToken);
}
