// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Terminal;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Terminal;
#endif

/// <summary>Connects <see cref="Console" /> to a console until it is disposed.</summary>
internal sealed class ConsoleConnection : IDisposable
{
    /// <summary>Leaves the console.</summary>
    private readonly IConsoleApi _api;

    /// <summary>The objects from before the connection.</summary>
    private readonly ConsoleText _previous;

    /// <summary>The objects of the connection.</summary>
    private readonly ConsoleText _current;

    /// <summary>One after the first call of <see cref="Dispose" />.</summary>
    private int _isDisposed;

    /// <summary>Initializes a new instance of the <see cref="ConsoleConnection"/> class, and makes <see cref="Console" /> use the console.</summary>
    /// <param name="api">Leaves the console.</param>
    /// <param name="previous">The objects from before the connection.</param>
    /// <param name="current">The objects for the console. The connection owns them.</param>
    internal ConsoleConnection(IConsoleApi api, ConsoleText previous, ConsoleText current)
    {
        _api = api;
        _previous = previous;
        _current = current;
        _current.Use();
    }

    /// <summary>Restores the previous objects and leaves the console, once.</summary>
    public void Dispose()
    {
        if (Interlocked.Exchange(ref _isDisposed, 1) != 0)
        {
            return;
        }

        _previous.Use();

        // Windows can use the numbers of the old handles for other files, so code that kept one of these objects must get an exception and
        // not write there. Only text for a file from the start of the process still arrives.
        _current.Input.Dispose();
        _current.Output.Dispose();
        _current.Error.Dispose();
        _api.Free();
        ConsoleControl.Register();
    }
}
