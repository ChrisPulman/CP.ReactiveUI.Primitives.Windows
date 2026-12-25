// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Terminal;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Terminal;
#endif

/// <summary>Describes a signal to a process with a console, and takes the answer of the application. All observers get the same object.</summary>
/// <param name="kind">The signal.</param>
/// <remarks>
/// Answer before your observer returns. The system does not see an answer that is set later, for example by an observer behind an
/// operator that changes the thread, such as ObserveOn.
/// </remarks>
[DebuggerDisplay("{Kind}, Handled = {Handled}")]
public sealed class ConsoleControlMessage(ConsoleControlKind kind)
{
    /// <summary>Gets the signal.</summary>
    public ConsoleControlKind Kind { get; } = kind;

    /// <summary>
    /// Gets or sets a value indicating whether the application handles the signal. The process then goes on after CTRL+C and CTRL+BREAK,
    /// and the handlers that were added earlier do not get the signal. A handler that was added after the first subscription, for example
    /// with <see cref="Console.CancelKeyPress" />, gets the signal first and can take it. This cannot stop the end of the process after
    /// <see cref="ConsoleControlKind.Close" />. Once set, it stays set.
    /// </summary>
    public bool Handled
    {
        get;
        set => field |= value;
    }
}
