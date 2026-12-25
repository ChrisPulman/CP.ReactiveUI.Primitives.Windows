// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Messaging;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Messaging;
#endif

/// <summary>Selects the sessions that a <see cref="WindowsSessionListener"/> observes.</summary>
public enum SessionListenerScope
{
    /// <summary>Only the session of this process.</summary>
    CurrentSession = 0,

    /// <summary>
    /// All sessions of this computer. <see cref="SharedMessageWindow"/> then gets the message <c>WM_WTSSESSION_CHANGE</c> for all sessions until
    /// the last <see cref="WindowsSessionListener"/> of the process ends. Other listeners still report only their own scope.
    /// </summary>
    AllSessions = 1,
}
