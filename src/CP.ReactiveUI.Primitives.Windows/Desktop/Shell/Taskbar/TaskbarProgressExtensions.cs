// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Taskbar;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Taskbar;
#endif

/// <summary>Shows the progress of observable work on a taskbar button.</summary>
public static class TaskbarProgressExtensions
{
    /// <summary>Provides extension members for work without a known length.</summary>
    /// <typeparam name="T">The value type.</typeparam>
    /// <param name="source">The work.</param>
    extension<T>(IObservable<T> source)
    {
        /// <summary>Forwards the values and shows an animation on a taskbar button until the work ends.</summary>
        /// <param name="button">The taskbar button.</param>
        /// <returns>The same values as the source, on the same thread. Each subscription starts the work once.</returns>
        /// <exception cref="ArgumentNullException">The source or <paramref name="button"/> is <see langword="null"/>.</exception>
        /// <remarks>
        /// The animation starts with the subscription. It disappears when the work completes or the subscription ends early. After an error, the
        /// button shows a full red bar until the next progress or <see cref="TaskbarButton.ClearProgress"/>. When two streams use one button,
        /// the last value counts. The disposal of the button does not stop the work.
        /// </remarks>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IObservable<T> ShowActivityOnTaskbar(TaskbarButton button) => Show(source, button, TaskbarProgressState.Indeterminate, static _ => 0D);
    }

    /// <summary>Provides extension members for work that reports its progress.</summary>
    /// <param name="source">The completed part from 0 to 1.</param>
    extension(IObservable<double> source)
    {
        /// <summary>Forwards the progress and shows it on a taskbar button until the work ends.</summary>
        /// <param name="button">The taskbar button.</param>
        /// <returns>The same values as the source, on the same thread. Each subscription starts the work once.</returns>
        /// <exception cref="ArgumentNullException">The source or <paramref name="button"/> is <see langword="null"/>.</exception>
        /// <remarks>
        /// The progress starts at zero with the subscription. It disappears when the work completes or the subscription ends early. After an
        /// error, the button shows a red bar until the next progress or <see cref="TaskbarButton.ClearProgress"/>. When two streams use one
        /// button, the last value counts. The disposal of the button does not stop the work.
        /// </remarks>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IObservable<double> ShowOnTaskbar(TaskbarButton button) => Show(source, button, TaskbarProgressState.Normal, static value => value);
    }

    /// <summary>Creates the stream that shows its progress.</summary>
    /// <typeparam name="T">The value type.</typeparam>
    /// <param name="source">The work.</param>
    /// <param name="button">The taskbar button.</param>
    /// <param name="state">The state while the work runs.</param>
    /// <param name="getPart">Gets the completed part from a value.</param>
    /// <returns>The stream.</returns>
    private static IObservable<T> Show<T>(IObservable<T> source, TaskbarButton button, TaskbarProgressState state, Func<T, double> getPart)
    {
        Throw.IfNull(source, nameof(source));
        Throw.IfNull(button, nameof(button));
        return ReactiveSignal.CreateSafe<T>(observer =>
        {
            TaskbarProgressObserver<T> progress = new(observer, button, state, getPart);
            progress.Connect(source);
            return progress;
        });
    }
}
