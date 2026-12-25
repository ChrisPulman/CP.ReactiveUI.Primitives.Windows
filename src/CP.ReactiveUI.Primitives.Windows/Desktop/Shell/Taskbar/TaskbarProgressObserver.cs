// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Taskbar;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Taskbar;
#endif

/// <summary>Shows the values of one subscription on a taskbar button and forwards them. Only the first end changes the button, so a later stream can use it.</summary>
/// <typeparam name="T">The value type.</typeparam>
/// <param name="observer">The destination observer.</param>
/// <param name="button">The taskbar button.</param>
/// <param name="state">The state while the work runs.</param>
/// <param name="getPart">Gets the completed part from a value.</param>
internal sealed class TaskbarProgressObserver<T>(
    IObserver<T> observer,
    TaskbarButton button,
    TaskbarProgressState state,
    Func<T, double> getPart) : IObserver<T>, IDisposable
{
    /// <summary>Synchronizes the progress with the end, so that no value appears after the end. It is not held while the observer runs.</summary>
    private readonly Lock _gate = new();

    /// <summary>The subscription to the work.</summary>
    private readonly AssignmentSlot _subscription = new();

    /// <summary>The last completed part.</summary>
    private double _part;

    /// <summary>Whether the progress has ended.</summary>
    private bool _hasEnded;

    /// <inheritdoc />
    public void OnNext(T value)
    {
        Show(getPart(value));
        observer.OnNext(value);
    }

    /// <inheritdoc />
    public void OnError(Exception error)
    {
        // An empty red bar would be invisible.
        End(TaskbarProgressState.Error, _part > 0D ? _part : 1D);
        observer.OnError(error);
    }

    /// <inheritdoc />
    public void OnCompleted()
    {
        End(TaskbarProgressState.None, 0D);
        observer.OnCompleted();
    }

    /// <inheritdoc />
    public void Dispose()
    {
        End(TaskbarProgressState.None, 0D);
        _subscription.Dispose();
    }

    /// <summary>Shows that the work starts, and starts it.</summary>
    /// <param name="source">The work.</param>
    internal void Connect(IObservable<T> source)
    {
        Show(0D);
        try
        {
            _subscription.Create(source.Subscribe(this));
        }
        catch
        {
            Dispose();
            throw;
        }
    }

    /// <summary>Shows a completed part while the work runs.</summary>
    /// <param name="part">The completed part.</param>
    private void Show(double part)
    {
        lock (_gate)
        {
            if (_hasEnded)
            {
                return;
            }

            _part = part;
            _ = button.TrySetProgress(state, part);
        }
    }

    /// <summary>Shows how the work ended, but only for the first end.</summary>
    /// <param name="endState">The last state.</param>
    /// <param name="part">The completed part.</param>
    private void End(TaskbarProgressState endState, double part)
    {
        lock (_gate)
        {
            if (_hasEnded)
            {
                return;
            }

            _hasEnded = true;
            _ = button.TrySetProgress(endState, part);
        }
    }
}
