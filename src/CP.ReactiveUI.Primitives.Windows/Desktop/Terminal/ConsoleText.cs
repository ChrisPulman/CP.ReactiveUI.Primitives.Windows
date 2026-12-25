// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Terminal;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Terminal;
#endif

/// <summary>The three objects that <see cref="Console" /> uses for text.</summary>
/// <param name="Input">Reads the input.</param>
/// <param name="Output">Writes the output.</param>
/// <param name="Error">Writes the errors.</param>
internal sealed record ConsoleText(TextReader Input, TextWriter Output, TextWriter Error)
{
    /// <summary>Gets the objects that <see cref="Console" /> uses now.</summary>
    /// <returns>The objects.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static ConsoleText Capture() => new(Console.In, Console.Out, Console.Error);

    /// <summary>Makes <see cref="Console" /> use these objects.</summary>
    internal void Use()
    {
        Console.SetIn(Input);
        Console.SetOut(Output);
        Console.SetError(Error);
    }
}
