// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Input;
#endif
/// <summary>Converts native event timestamps, which count the milliseconds since Windows started.</summary>
internal static class NativeEventTime
{
    /// <summary>Gets the current native timestamp. Like the timestamps of events, it includes the time that the system was asleep.</summary>
    internal static uint TickCount => unchecked((uint)Kernel32Api.GetTickCount64());

    /// <summary>Gets the time of an event.</summary>
    /// <param name="timeProvider">The time provider.</param>
    /// <param name="timeStamp">The native timestamp of the event.</param>
    /// <param name="tickCount">The current native timestamp, which restarts at zero after 49.7 days.</param>
    /// <returns>The local time of the event.</returns>
    internal static DateTimeOffset GetEventTime(TimeProvider timeProvider, uint timeStamp, uint tickCount)
    {
        Throw.IfNull(timeProvider, nameof(timeProvider));
        return timeProvider.GetLocalNow().Subtract(TimeSpan.FromMilliseconds(unchecked(tickCount - timeStamp)));
    }
}
