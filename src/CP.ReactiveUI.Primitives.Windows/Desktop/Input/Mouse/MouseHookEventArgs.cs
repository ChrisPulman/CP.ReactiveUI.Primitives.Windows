// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Mouse;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Input.Mouse;
#endif
/// <summary>Information on mouse changes.</summary>
[System.Diagnostics.DebuggerDisplay("MouseHookEventArgs: {Handled}")]
public class MouseHookEventArgs : EventArgs
{
    /// <summary>Gets or sets set this to true if the event is handled, other event-handlers in the chain will not be called.</summary>
    public bool Handled { get; set; }

    /// <summary>Gets or sets the x- and y-coordinates of the cursor, in per-monitor-aware screen coordinates.</summary>
    public NativePoint Point { get; set; }

    /// <summary>Gets or sets the mouse message.</summary>
    public WindowsMessages WindowsMessage { get; set; }

    /// <summary>
    /// Gets the distance of a WM_MOUSEWHEEL or WM_MOUSEHWHEEL message, or zero for another message.
    /// One wheel click is 120. A positive value is a rotation away from the user, or to the right.
    /// </summary>
    public int WheelDelta { get; internal set; }

    /// <summary>
    /// Gets the extra button of an X button message, which is <see cref="MouseButtons.XButton1" /> or <see cref="MouseButtons.XButton2" />.
    /// The value is <see cref="MouseButtons.None" /> for another message.
    /// </summary>
    public MouseButtons XButton { get; internal set; }

    /// <summary>Gets details about the mouse event.</summary>
    public ExtendedMouseFlags Flags { get; internal set; }

    /// <summary>Gets the timestamp of the event, in milliseconds since Windows started.</summary>
    public uint TimeStamp { get; internal set; }

    /// <summary>Gets the DateTimeOffset for this event.</summary>
    public DateTimeOffset EventTime => GetEventTime(TimeProvider.System);

    /// <summary>Gets a value indicating whether another process injected this event.</summary>
    public bool IsInjectedByProcess => (Flags & ExtendedMouseFlags.Injected) != 0;

    /// <summary>Gets a value indicating whether a lower-integrity process injected this event.</summary>
    public bool IsInjectedByLowerIntegrityLevelProcess => IsInjectedByProcess && (Flags & ExtendedMouseFlags.LowerIntegretyInjected) != 0;

    /// <summary>Gets the event time using the supplied time provider.</summary>
    /// <param name="timeProvider">The time provider.</param>
    /// <returns>The calculated event time.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="timeProvider"/> is <see langword="null"/>.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public DateTimeOffset GetEventTime(TimeProvider timeProvider) =>
        NativeEventTime.GetEventTime(timeProvider, TimeStamp, unchecked((uint)Environment.TickCount));
}
