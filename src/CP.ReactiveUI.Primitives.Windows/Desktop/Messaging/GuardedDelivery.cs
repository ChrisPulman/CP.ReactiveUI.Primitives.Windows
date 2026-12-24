// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Messaging;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Messaging;
#endif
/// <summary>Notifies observers without letting their exceptions reach the caller, which can be a native window procedure.</summary>
internal static class GuardedDelivery
{
    /// <summary>The logger for exceptions that no observer handled.</summary>
    private static readonly HostLogger Log = new(typeof(GuardedDelivery));

    /// <summary>Delivers a value. An exception of the observer is passed to its error handler.</summary>
    /// <typeparam name="T">The value type.</typeparam>
    /// <param name="observer">The observer to notify.</param>
    /// <param name="value">The value to deliver.</param>
    /// <returns><see langword="true"/> when the observer accepted the value; <see langword="false"/> when it threw.</returns>
    internal static bool TryNext<T>(IObserver<T> observer, T value)
    {
        try
        {
            observer.OnNext(value);
            return true;
        }
        catch (Exception exception)
        {
            Error(observer, exception);
            return false;
        }
    }

    /// <summary>Delivers an error. An exception of the error handler is logged.</summary>
    /// <typeparam name="T">The value type.</typeparam>
    /// <param name="observer">The observer to notify.</param>
    /// <param name="error">The error to deliver.</param>
    internal static void Error<T>(IObserver<T> observer, Exception error)
    {
        try
        {
            observer.OnError(error);
        }
        catch (Exception exception)
        {
            Report(exception);
        }
    }

    /// <summary>Delivers a completion. An exception of the completion handler is logged.</summary>
    /// <typeparam name="T">The value type.</typeparam>
    /// <param name="observer">The observer to notify.</param>
    internal static void Completed<T>(IObserver<T> observer)
    {
        try
        {
            observer.OnCompleted();
        }
        catch (Exception exception)
        {
            Report(exception);
        }
    }

    /// <summary>Logs an exception that no observer handled.</summary>
    /// <param name="exception">The exception to log.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static void Report(Exception exception) => Log.ObserverFailed(exception);
}
