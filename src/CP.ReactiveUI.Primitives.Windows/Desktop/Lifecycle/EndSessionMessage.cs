// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Lifecycle;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Lifecycle;
#endif
/// <summary>Represents a message indicating that a Windows session is ending.</summary>
/// <param name="Msg">The Windows message type associated with the session end event.</param>
/// <param name="EndSessionReason">The reason for the session termination, specifying why the session is ending.</param>
/// <remarks>This value only describes the event. To answer the system, supply handlers to
/// <see cref="ApplicationRestartManager.ObserveEndSessionMessages(Func{EndSessionReasons, bool}, Func{EndSessionReasons, bool})"/>.</remarks>
[System.Diagnostics.DebuggerDisplay("EndSessionMessage: {Handled}")]
public readonly record struct EndSessionMessage(WindowsMessages Msg, EndSessionReasons EndSessionReason)
{
    /// <summary>Gets a value indicating whether the message has been handled. The system does not see this value.</summary>
    public bool Handled { get; init; }

    /// <summary>Gets the result that the creator of this value recorded. The system does not see this value.</summary>
    public int Result { get; init; }
}
