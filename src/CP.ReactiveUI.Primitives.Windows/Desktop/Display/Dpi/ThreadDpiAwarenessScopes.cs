// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Display.Dpi;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Display.Dpi;
#endif

/// <summary>
/// Restores the DPI awareness context of a thread. The scopes of a thread can end in any order: the context changes back when the
/// newest open scope ends, and an older scope that ends first passes its context on to the next newer one. A scope that was opened
/// outside of a window procedure must end outside of it too, because Windows gives the thread its earlier context back when the
/// procedure returns.
/// </summary>
internal static class ThreadDpiAwarenessScopes
{
    /// <summary>The scopes of the calling thread, from the oldest to the newest.</summary>
    [ThreadStatic]
    private static List<PreviousContext> _scopes;

    /// <summary>Creates a scope for a change that was made to the context of the calling thread.</summary>
    /// <param name="previousContext">The context handle that the thread had before the change.</param>
    /// <returns>A scope that restores the context. It changes nothing when it is disposed on another thread.</returns>
    internal static IDisposable Create(IntPtr previousContext)
    {
        var scopes = _scopes ??= [];
        while (scopes.Count > 0 && scopes[scopes.Count - 1].HasEnded)
        {
            scopes.RemoveAt(scopes.Count - 1);
        }

        var scope = new PreviousContext { Handle = previousContext };
        scopes.Add(scope);
        return Scope.Create(scope, End);
    }

    /// <summary>Ends a scope. A scope that ends on another thread stays in the list of its own thread, marked as ended.</summary>
    /// <param name="scope">The scope to end.</param>
    private static void End(PreviousContext scope)
    {
        scope.HasEnded = true;
        var scopes = _scopes;
        var index = scopes?.IndexOf(scope) ?? -1;
        if (index < 0)
        {
            return;
        }

        var newer = scopes.FindIndex(index, static candidate => !candidate.HasEnded);
        if (newer < 0)
        {
            scopes.RemoveRange(index, scopes.Count - index);
            _ = NativeDpiMethods.NativeMethods.SetThreadDpiAwarenessContext(scope.Handle);
            return;
        }

        scopes[newer].Handle = scope.Handle;
        scopes.RemoveRange(index, newer - index);
    }

    /// <summary>Holds the context to restore when a scope ends.</summary>
    private sealed class PreviousContext
    {
        /// <summary>A value indicating whether the scope ended.</summary>
        private volatile bool _hasEnded;

        /// <summary>Gets or sets the context handle that the thread had before the change.</summary>
        internal IntPtr Handle { get; set; }

        /// <summary>Gets or sets a value indicating whether the scope ended.</summary>
        internal bool HasEnded
        {
            get => _hasEnded;
            set => _hasEnded = value;
        }
    }
}
