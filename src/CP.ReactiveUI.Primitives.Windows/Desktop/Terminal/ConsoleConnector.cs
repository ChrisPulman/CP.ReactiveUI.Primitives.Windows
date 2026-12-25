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

/// <summary>Attaches this process to a console, or opens one, and connects <see cref="Console" /> to it.</summary>
/// <param name="api">The functions of Windows.</param>
internal sealed class ConsoleConnector(IConsoleApi api)
{
    /// <summary>The number of the standard input (STD_INPUT_HANDLE).</summary>
    internal const int StandardInput = -10;

    /// <summary>The number of the standard output (STD_OUTPUT_HANDLE).</summary>
    internal const int StandardOutput = -11;

    /// <summary>The number of the standard error output (STD_ERROR_HANDLE).</summary>
    internal const int StandardError = -12;

    /// <summary>The type of a file on a disk (FILE_TYPE_DISK).</summary>
    private const uint DiskFile = 1;

    /// <summary>The type of a pipe (FILE_TYPE_PIPE).</summary>
    private const uint Pipe = 3;

    /// <summary>The number of the code page UTF-8.</summary>
    private const uint Utf8CodePage = 65_001;

    /// <summary>The size of the buffers, in characters or bytes. It is the size that <see cref="Console" /> uses.</summary>
    private const int BufferSize = 256;

    /// <summary>UTF-8 without the mark at the start, which a console would show as a character.</summary>
    private static readonly UTF8Encoding Utf8 = new(encoderShouldEmitUTF8Identifier: false);

    /// <summary>The files and pipes from the start of the process, or null before the first console.</summary>
    private RedirectedStreams? _redirected;

    /// <summary>Gets the encoding of a code page of a console.</summary>
    /// <param name="codePage">The number of the code page, or zero when it is not known.</param>
    /// <returns>The encoding.</returns>
    /// <remarks><see cref="Console.OutputEncoding" /> keeps its first value, which can come from the time without a console.</remarks>
    internal static Encoding GetEncoding(uint codePage) =>
#if NETFRAMEWORK
        codePage == Utf8CodePage ? Utf8 : Encoding.GetEncoding(checked((int)codePage));
#else
        codePage == Utf8CodePage ? Utf8 : CodePagesEncodingProvider.Instance.GetEncoding(checked((int)codePage)) ?? Utf8;
#endif

    /// <summary>Attaches to the console of the process that started this one.</summary>
    /// <param name="console">An object that leaves the console, or null.</param>
    /// <returns><see langword="true" /> on success.</returns>
    internal bool TryAttachToParent([NotNullWhen(true)] out IDisposable? console)
    {
        console = TryOpen(api.AttachToParent);
        return console is not null;
    }

    /// <summary>Opens a new console.</summary>
    /// <param name="title">The title of the window.</param>
    /// <returns>An object that closes the console.</returns>
    /// <exception cref="NativeWin32Exception">Windows did not open a console.</exception>
    internal IDisposable Create(string title)
    {
        Throw.IfNull(title, nameof(title));
        var console = TryOpen(api.Allocate) ?? throw new NativeWin32Exception(Marshal.GetLastWin32Error());
        try
        {
            api.SetTitle(title);
            return console;
        }
        catch
        {
            console.Dispose();
            throw;
        }
    }

    /// <summary>Creates a reader. Like the writers, it ends with the stream of a console.</summary>
    /// <param name="redirected">The file or pipe from the start of the process, which stays open for later consoles, or null.</param>
    /// <param name="open">Opens the stream of the console.</param>
    /// <param name="encoding">The encoding.</param>
    /// <returns>The reader.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static StreamReader CreateReader(Stream? redirected, Func<Stream> open, Encoding encoding) =>
        new(redirected ?? open(), encoding, detectEncodingFromByteOrderMarks: false, BufferSize, leaveOpen: redirected is not null);

    /// <summary>
    /// Creates a writer that sends each text at once. The writer closes the stream of a console with itself, because a writer that leaves
    /// its stream open still writes after its disposal.
    /// </summary>
    /// <param name="redirected">The file or pipe from the start of the process, which stays open for later consoles, or null.</param>
    /// <param name="open">Opens the stream of the console.</param>
    /// <param name="encoding">The encoding.</param>
    /// <returns>The writer.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static StreamWriter CreateWriter(Stream? redirected, Func<Stream> open, Encoding encoding) =>
        new(redirected ?? open(), encoding, BufferSize, leaveOpen: redirected is not null) { AutoFlush = true };

    /// <summary>Opens a console and connects <see cref="Console" /> to it.</summary>
    /// <param name="open">Opens the console. Returns <see langword="false" /> and sets the Windows error when it cannot.</param>
    /// <returns>The connection, or null. The Windows error is still set then.</returns>
    private ConsoleConnection? TryOpen(Func<bool> open)
    {
        // Windows replaces the standard handles with handles of the console, so this looks for files and pipes before that. Later calls
        // use the first result, because the handles of a console that the process has left are not valid any more.
        var previous = ConsoleText.Capture();
        var redirected = _redirected ?? new RedirectedStreams(
            IsRedirected(StandardInput) ? api.OpenInput() : null,
            IsRedirected(StandardOutput) ? api.OpenOutput() : null,
            IsRedirected(StandardError) ? api.OpenError() : null);
        if (!open())
        {
            return null;
        }

        _redirected = redirected;
        ConsoleControl.Register();
        var encoding = GetEncoding(api.GetOutputCodePage());
        return new(
            api,
            previous,
            new(
                CreateReader(redirected.Input, api.OpenInput, GetEncoding(api.GetInputCodePage())),
                CreateWriter(redirected.Output, api.OpenOutput, encoding),
                CreateWriter(redirected.Error, api.OpenError, encoding)));
    }

    /// <summary>Gets whether a standard handle belongs to a file or to a pipe.</summary>
    /// <param name="standardHandle">The number of the handle.</param>
    /// <returns><see langword="true" /> for a file or a pipe.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private bool IsRedirected(int standardHandle) => api.GetFileType(standardHandle) is DiskFile or Pipe;

    /// <summary>The files and pipes that the process got when it was started. The process owns their handles.</summary>
    /// <param name="Input">The input, or null.</param>
    /// <param name="Output">The output, or null.</param>
    /// <param name="Error">The output for errors, or null.</param>
    private sealed record RedirectedStreams(Stream? Input, Stream? Output, Stream? Error);
}
