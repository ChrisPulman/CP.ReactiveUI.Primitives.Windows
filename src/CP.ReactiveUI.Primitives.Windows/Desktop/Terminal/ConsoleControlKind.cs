// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Terminal;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Terminal;
#endif

/// <summary>Defines the signals that Windows sends to a process with a console.</summary>
public enum ConsoleControlKind
{
    /// <summary>The user pressed CTRL+C.</summary>
    CtrlC = 0,

    /// <summary>The user pressed CTRL+BREAK.</summary>
    CtrlBreak = 1,

    /// <summary>The user closes the console window or ends the task. The process ends when the observers return, or after five seconds.</summary>
    Close = 2,

    /// <summary>A user signs out. Only services get this signal, and it can be about any user.</summary>
    Logoff = 5,

    /// <summary>The system shuts down. Only services get this signal.</summary>
    Shutdown = 6,
}
