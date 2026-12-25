// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Power;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Power;
#endif

/// <summary>Keeps the computer awake while a stream has subscribers.</summary>
public static class PowerRequestExtensions
{
    /// <summary>Extends a stream.</summary>
    /// <typeparam name="T">The value type.</typeparam>
    /// <param name="source">The stream.</param>
    extension<T>(IObservable<T> source)
    {
        /// <summary>Keeps the system awake during each subscription, until the stream ends or the subscription is disposed.</summary>
        /// <param name="reason">The reason, for example "Copying files".</param>
        /// <returns>
        /// The same values. A subscription ends with a <see cref="NativeWin32Exception" /> when Windows refuses the request, and the source
        /// then does not start. A subscription also ends when its observer throws an exception.
        /// </returns>
        /// <exception cref="ArgumentNullException">The stream or the reason is <see langword="null" />.</exception>
        /// <exception cref="ArgumentException">The reason is empty or only has white space.</exception>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IObservable<T> KeepSystemAwake(string reason) => Create(source, reason, PowerRequest.KeepSystemAwake);

        /// <summary>Keeps the system awake and the display on during each subscription, until the stream ends or the subscription is disposed.</summary>
        /// <param name="reason">The reason, for example "Playing a video".</param>
        /// <returns>
        /// The same values. A subscription ends with a <see cref="NativeWin32Exception" /> when Windows refuses the request, and the source
        /// then does not start. A subscription also ends when its observer throws an exception.
        /// </returns>
        /// <exception cref="ArgumentNullException">The stream or the reason is <see langword="null" />.</exception>
        /// <exception cref="ArgumentException">The reason is empty or only has white space.</exception>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IObservable<T> KeepDisplayOn(string reason) => Create(source, reason, PowerRequest.KeepDisplayOn);
    }

    /// <summary>Creates a stream that holds a request during each subscription.</summary>
    /// <typeparam name="T">The value type.</typeparam>
    /// <param name="source">The source of the values.</param>
    /// <param name="reason">The reason of the request.</param>
    /// <param name="start">Starts a request.</param>
    /// <returns>The stream with the requests.</returns>
    private static IObservable<T> Create<T>(IObservable<T> source, string reason, Func<string, IDisposable> start)
    {
        Throw.IfNull(source, nameof(source));
        Throw.IfNullOrWhiteSpace(reason, nameof(reason));
        return ReactiveSignal.CreateSafe<T>(observer =>
        {
            IDisposable request;
            try
            {
                request = start(reason);
            }
            catch (NativeWin32Exception exception)
            {
                observer.OnError(exception);
                return EmptyDisposable.Instance;
            }

            var subscription = new PowerRequestObserver<T>(observer, request);
            subscription.Connect(source);
            return subscription;
        });
    }
}
