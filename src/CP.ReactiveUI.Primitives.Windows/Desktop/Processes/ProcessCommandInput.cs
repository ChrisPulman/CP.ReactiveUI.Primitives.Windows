// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using System.Text;

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Processes;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Processes;
#endif

/// <summary>
/// Writes the lines of a stream to the standard input of a process, on its own background thread. The source of the lines never waits for a
/// process that does not read.
/// </summary>
/// <param name="writer">The standard input, which this object closes.</param>
/// <param name="encoding">The encoding of the lines.</param>
/// <param name="fail">Receives an error of the source or of the encoding.</param>
internal sealed class ProcessCommandInput(StreamWriter writer, Encoding encoding, Action<Exception> fail) : IObserver<string>, IDisposable
{
    /// <summary>The lines that are not written yet. The queue synchronizes the threads.</summary>
    private readonly Queue<string> _lines = new();

    /// <summary>The subscription to the source.</summary>
    private readonly AssignmentSlot _source = new();

    /// <summary>A value indicating whether no more lines come.</summary>
    private bool _isComplete;

    /// <summary>Leaves the source and closes the standard input without the lines that are not written yet.</summary>
    public void Dispose()
    {
        _source.Dispose();
        lock (_lines)
        {
            _lines.Clear();
        }

        OnCompleted();
    }

    /// <inheritdoc />
    public void OnNext(string value)
    {
        lock (_lines)
        {
            _lines.Enqueue(value);
            Monitor.Pulse(_lines);
        }
    }

    /// <inheritdoc />
    public void OnError(Exception error)
    {
        OnCompleted();
        fail(error);
    }

    /// <inheritdoc />
    public void OnCompleted()
    {
        lock (_lines)
        {
            _isComplete = true;
            Monitor.Pulse(_lines);
        }
    }

    /// <summary>Starts to write.</summary>
    /// <param name="lines">The source, or <see langword="null"/> to close the standard input at once.</param>
    internal void Start(IObservable<string>? lines)
    {
        if (lines is null)
        {
            Close();
            return;
        }

        new Thread(Write) { IsBackground = true, Name = "Process input" }.Start();
        try
        {
            _source.Create(lines.Subscribe(this));
        }
        catch (Exception exception)
        {
            OnError(exception);
        }
    }

    /// <summary>Writes lines until the source ends or the process closes its input.</summary>
    private void Write()
    {
        try
        {
            while (TryTake(out var line))
            {
                // The writer of .NET puts a byte order mark before the first line of some encodings.
                var bytes = encoding.GetBytes(string.Concat(line, Environment.NewLine));
                writer.BaseStream.Write(bytes, 0, bytes.Length);
                writer.BaseStream.Flush();
            }
        }
        catch (IOException)
        {
            // The process ended or closed its input, so nobody reads the other lines.
            Dispose();
        }
        catch (Exception exception)
        {
            fail(exception);
        }

        Close();
    }

    /// <summary>Waits for the next line.</summary>
    /// <param name="line">Receives the line.</param>
    /// <returns><see langword="false"/> after the last line.</returns>
    private bool TryTake(out string? line)
    {
        lock (_lines)
        {
            while (_lines.Count == 0 && !_isComplete)
            {
                _ = Monitor.Wait(_lines);
            }

            if (_lines.Count == 0)
            {
                line = null;
                return false;
            }

            line = _lines.Dequeue();
            return true;
        }
    }

    /// <summary>Closes the standard input.</summary>
    private void Close()
    {
        try
        {
            writer.Dispose();
        }
        catch (IOException)
        {
            // The stream still had the bytes that the process did not read. Its handle is closed.
            _source.Dispose();
        }
    }
}
