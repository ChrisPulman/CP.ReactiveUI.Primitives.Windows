// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files;
#endif

/// <summary>Runs one file operation for one observer. The end of the subscription cancels it.</summary>
/// <param name="request">The actions and rules.</param>
/// <param name="engine">Runs the operation.</param>
/// <param name="observer">Receives the reports.</param>
internal sealed class ShellFileOperationSubscription(
    ShellFileOperationRequest request,
    IShellFileOperationEngine engine,
    IObserver<ShellFileOperationProgress> observer) : IFileOperationMonitor, IDisposable
{
    /// <summary>Whether the observer gets no more reports.</summary>
    private volatile bool _isCancelled;

    /// <summary>The completed share of the work in the last report.</summary>
    private double _fraction;

    /// <inheritdoc />
    public bool IsCancelled => _isCancelled;

    /// <inheritdoc />
    public void Dispose() => _isCancelled = true;

    /// <inheritdoc />
    public void Report(ShellFileOperationProgress progress)
    {
        _fraction = progress.Fraction;
        if (!_isCancelled && !GuardedDelivery.TryNext(observer, progress))
        {
            _isCancelled = true;
        }
    }

    /// <summary>Runs the operation on the current thread, which belongs to this subscription.</summary>
    internal void Run()
    {
        if (_isCancelled)
        {
            return;
        }

        try
        {
            var result = ComApartment.Run(ApartmentState.STA, () => engine.Run(request, this));
            Report(new() { Kind = ShellFileOperationProgressKind.Completed, Fraction = result.IsSuccess ? 1D : _fraction, Result = result });
            if (!_isCancelled)
            {
                GuardedDelivery.Completed(observer);
            }
        }
        catch (Exception exception)
        {
            if (!_isCancelled)
            {
                GuardedDelivery.Error(observer, exception);
            }
        }
    }
}
