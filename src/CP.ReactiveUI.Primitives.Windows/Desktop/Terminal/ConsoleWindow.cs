// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using System.Diagnostics.CodeAnalysis;

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Terminal;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Terminal;
#endif

/// <summary>Gives an application with windows a console, so <see cref="Console" /> can write text and read input.</summary>
/// <remarks>
/// A process has one console at most. When the user closes the console window, Windows ends all processes that use it, this one too.
/// </remarks>
public static class ConsoleWindow
{
    /// <summary>Opens the consoles of this process.</summary>
    private static readonly ConsoleConnector Connector = new(new ConsoleApi());

    /// <summary>Uses the console of the process that started this one, for example a command prompt.</summary>
    /// <param name="console">An object that leaves the console, or <see langword="null" /> when the method returns <see langword="false" />.</param>
    /// <returns>
    /// <see langword="true" /> when <see cref="Console" /> uses that console now; <see langword="false" /> when there is none, or when this
    /// process has a console already.
    /// </returns>
    /// <remarks>
    /// The command prompt does not wait for an application with windows, so it shows its next prompt before the text of the application.
    /// Text that the user redirected to a file or to another program still goes there, but text for <c>NUL</c> appears in the console.
    /// Disposing the object gives <see cref="Console" /> its previous objects again.
    /// </remarks>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool TryAttachToParent([NotNullWhen(true)] out IDisposable? console) => Connector.TryAttachToParent(out console);

    /// <summary>Opens a new console window.</summary>
    /// <param name="title">The title of the window.</param>
    /// <returns>An object that closes the window and gives <see cref="Console" /> its previous objects again.</returns>
    /// <exception cref="ArgumentNullException">The title is null.</exception>
    /// <exception cref="ArgumentOutOfRangeException">The title is too long.</exception>
    /// <exception cref="NativeWin32Exception">Windows did not open the window. Error 5 means that this process has a console already.</exception>
    /// <remarks>Nobody sees the window of a service. Redirected text goes to its file and not to the window.</remarks>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static IDisposable Create(string title) => Connector.Create(title);
}
